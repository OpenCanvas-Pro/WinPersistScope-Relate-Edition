"""Controller for one guided investigation, delegates planner/decisions to frozen E/D/G03.

No semantic router. This is not the subprocess wire/lifecycle host.
"""
import hashlib
from pathlib import Path
import types
from evidence_binding import EvidenceSession, EvidenceError, capture_guard_type

E_SHA='8568c73650030f6633be2213dac2ac367c4be4e5b3dac36003ffcadf50243350'

def load_frozen(e_path, g03_path):
    e_path=Path(e_path).resolve()
    data=e_path.read_bytes()
    if hashlib.sha256(data).hexdigest()!=E_SHA:
        raise EvidenceError('FROZEN_E_PIN_MISMATCH')
    e=types.ModuleType('wps_frozen_e');e.__file__=str(e_path)
    exec(compile(data,str(e_path),'exec'),e.__dict__)
    return e,e.load_context(Path(g03_path))

def investigate(e, context, host, request, snapshot, *, model, scripted=False, planner_factory=None):
    # Inputs are host-owned configuration/selection, never free text from F1.6.
    if request.get('operation')!='investigate_guided':
        raise EvidenceError('GUIDED_REQUEST_REQUIRED')
    c,b,d,g,templates,oracle=context
    case=request['intent']['contractId']
    if case not in g.CASES or (not scripted and model not in e.MODELS):
        raise EvidenceError('GUIDED_CONFIGURATION_INVALID')
    if g.digest(g.DB)!=snapshot.snapshot_sha256:
        raise EvidenceError('ACTIVE_DATABASE_HASH_MISMATCH')
    lease=host.consume(request)
    session=EvidenceSession(host,lease,request,snapshot)
    guard=capture_guard_type(e)(g,c,templates,oracle,evidence_session=session,case_id=case)
    try:
        guard.start()
        guard.graph('before')
        planner=(d.SequencePlanner([c.TEMPLATE_TO_ALIAS[t] for t in g.CASES[case][1]])
                 if scripted else (planner_factory or c.OllamaLocalPlanner)(model))
        row=d.investigate(c,b,g,templates,oracle,case,planner,
                          planner_kind='scripted' if scripted else 'ollama',backend=guard,fallback=False)
        # Scripted is explicitly a control, not agent success; preserve planner field.
        return session.release(guard=guard,investigation=row)
    except Exception:
        try:host.finish(lease,success=False,final_guards_verified=False)
        except ValueError:pass
        # No result escapes this controller on a guard/model/host failure.
        raise
