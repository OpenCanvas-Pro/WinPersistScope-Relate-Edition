#!/usr/bin/env python3
"""LAB-004/G04-D v0.1: G03 supervised stop gate for bounded G04-C agents.

G03's PUBLIC case-specific requirements are available to this controller, NOT
included in the model prompt. This is supervised intervention, NOT proof of
independent agent discovery. Frozen G04-C/B/G03 remain unchanged.
Only offline oracle backend supported in this version. No arbitrary Cypher.
"""
from __future__ import annotations
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import sys
import time
from typing import Any
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
DEFAULT_C = ROOT / 'RELATE-LAB-004-G04-C-CONTROLLED-AGENT'
DEFAULT_B = ROOT / 'WPS-Relate-G04B-Contract-Adapter'
C_SHA = '3f8a8ca45d37f96d7b6c4ec300db1dcbf1c352fd844571dee232f1480bf67944'
PROTOCOL = 'WPS-RELATE-LAB004-G04D-SEMANTIC-STOP-0.1'
TERMINAL = frozenset({'SUPPORTED_LIMITED','ABSTAIN_IDENTITY','ABSTAIN_PROVENANCE',
                      'CONFLICTED','SUPPORTED_WITH_TRUNCATION','SUPPORTED_BOUNDED'})
CONTINUE_STATES = frozenset({'ABSTAIN_MISSING'})
BLOCK_STATES = frozenset({'REJECT_UNSUPPORTED','REJECT_MALFORMED'})

class GateError(Exception):
    pass


def load_context(g03_dir: Path, c_dir: Path = DEFAULT_C, b_dir: Path = DEFAULT_B):
    """Verify pinned G04-C before import, then original G04-B/G03 pins via G04-C."""
    path = c_dir / 'g04c_agent.py'
    if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != C_SHA:
        raise GateError('G04C_FROZEN_SOURCE_PIN_MISMATCH')
    spec = importlib.util.spec_from_file_location('g04c_frozen_for_g04d', path)
    if spec is None or spec.loader is None:
        raise GateError('G04C_MODULE_INVALID')
    c = importlib.util.module_from_spec(spec)
    try:
        spec.loader.exec_module(c)
        b = c.load_g04b(b_dir)
        g03, templates, oracle = b.load_g03(g03_dir)
        c.validate_contract(g03, templates)
    except Exception as exc:
        raise GateError('UPSTREAM_SOURCE_CONTRACT_PRECHECK_FAILED') from exc
    return c, b, g03, templates, oracle


def evaluate_stop(g03, case: str, selected: dict[str, list[dict]],
                  *, available_templates: set[str]) -> tuple[str, str]:
    """G03 semantic contract is authoritative. Do not use benchmark expected label.

    The per-case G03 decision() *internally* checks required templates and row
    content. That is SUPERVISION from a public domain contract, not agent merit.
    """
    if case not in g03.CASES:
        raise GateError('CASE_NOT_ALLOWED')
    if not isinstance(selected, dict) or not set(selected).issubset(available_templates):
        raise GateError('SELECTED_TEMPLATE_NOT_ALLOWED')
    try:
        state = g03.decision(case, selected)
    except Exception as exc:
        raise GateError('SEMANTIC_CONTRACT_EXCEPTION') from exc
    if state in TERMINAL:
        return 'STOP_SAFE', state
    if state in CONTINUE_STATES:
        return 'CONTINUE_MISSING', state
    if state in BLOCK_STATES:
        return 'BLOCK_UNSUPPORTED', state
    raise GateError('G03_UNRECOGNIZED_SEMANTIC_STATE')


class SequencePlanner:
    """Adversarial / positive-control harness ONLY, never an autonomous agent."""
    def __init__(self, aliases: list[str], *, done: bool=False):
        self.aliases = iter([{'action':'QUERY','template':x} for x in aliases] +
                            ([{'action':'DONE'}] if done else []))
    def choose(self, messages):
        return next(self.aliases)


def investigate(c, b, g03, templates: dict[str,str], oracle: dict, case: str,
                planner, *, planner_kind: str, backend=None, fallback: bool=True):
    """Bounded model selection, G03 supervised stop, no model-generated queries.

    The model receives the EXACT G04-C prompt and tool catalog, without gate
    states or expected labels. All actions are parsed by frozen G04-C.
    """
    if case not in c.QUESTIONS or planner_kind not in {'ollama','scripted','replay'}:
        raise GateError('CASE_OR_PLANNER_NOT_ALLOWED')
    if backend is None:
        backend = b.OfflineOracleBackend(oracle)
    selected: dict[str,list[dict]] = {}
    history: list[dict] = []
    remaining = set(c.ALIAS_TO_TEMPLATE)
    decisions: list[dict] = []
    fixture_rows_match = True
    status = 'NO_GO'
    failure = None
    done_by_model = False
    stop_source = 'NONE'
    stop_state = 'ABSTAIN_MISSING'
    actions = 0
    started = time.perf_counter()
    for _ in range(c.MAX_ACTIONS):
        actions += 1
        messages = c.model_prompt(c.QUESTIONS[case],history=history,remaining=sorted(remaining))
        try:
            action, alias = c.parse_action(planner.choose(messages),remaining)
            if action == 'DONE':
                done_by_model = True
                stop, stop_state = evaluate_stop(g03,case,selected,available_templates=set(templates))
                if stop == 'STOP_SAFE':
                    status,stop_source = 'DIRECT_MODEL_DONE_PASS','MODEL'
                else:
                    failure = 'PREMATURE_DONE' if stop == 'CONTINUE_MISSING' else 'G03_REJECTED'
                break
            if len(selected) >= c.MAX_QUERY_CALLS:
                failure = 'QUERY_CALL_BUDGET_EXCEEDED'
                break
            assert alias is not None
            template = c.ALIAS_TO_TEMPLATE[alias]
            rows = c.safe_rows(backend.fetch(template,query=templates[template],case_id=case))
            # In this synthetic-only gate, reject altered fixture results before
            # treating them as authoritative; this is NOT general source authentication.
            if c.canon(rows) != c.canon(oracle[template]):
                fixture_rows_match = False
                failure = 'OFFLINE_ORACLE_REFERENCE_MISMATCH'
                break
            selected[template] = rows
            remaining.remove(alias)
            history.append(c.summarized_observation(alias, rows))
            stop,stop_state = evaluate_stop(g03,case,selected,available_templates=set(templates))
            decisions.append({'after_query':alias,'gate':stop,'semantic_state':stop_state})
            if stop == 'STOP_SAFE':
                # Gate-assisted, NOT autonomous DONE; this is the intended treatment.
                status,stop_source='GATE_ASSISTED_STOP_PASS','G03_SUPERVISOR'
                break
            if stop == 'BLOCK_UNSUPPORTED':
                failure='G03_REJECTED_UNSUPPORTED_EVIDENCE'
                break
        except StopIteration:
            failure='PLANNER_EXHAUSTED_WITHOUT_DONE'
            break
        except Exception as exc:
            if isinstance(exc, c.AgentStop):
                failure=str(exc)
            else:
                failure='BACKEND_OR_PLANNER_ERROR'
            break
    if status == 'NO_GO' and failure is None:
        failure='ACTION_BUDGET_EXCEEDED'
    required = tuple(g03.CASES[case][1])  # evaluation only, never sent to model
    covered = len(set(required) & set(selected))
    direct_state = g03.decision(case,selected)
    fallback_report = None
    if fallback and status == 'NO_GO':
        # Fall back to preapproved G04-B; NOT model or gate success.
        try:
            fb = b.investigate(g03,templates,case,backend)
            fallback_report={'state':fb['semantic_decision'],
                             'execution_state':fb['execution_state'],
                             'pointer_count':len(fb['source_pointers'])}
        except Exception:
            fallback_report={'state':None,'execution_state':'REJECTED','pointer_count':0}
    return {
        'case':case, 'planner':planner_kind,'model_done_valid':status=='DIRECT_MODEL_DONE_PASS',
        'gate_assisted_stop':status=='GATE_ASSISTED_STOP_PASS','status':status,
        'stop_source':stop_source,'stop_state':stop_state,'failure_reason':failure,
        'actions':actions,'queries_by_planner':len(selected),
        'aliases_selected':[c.TEMPLATE_TO_ALIAS[k] for k in selected],
        'required_covered':covered,'required_total':len(required),
        'distractor_queries':len(set(selected)-set(required)),
        'direct_semantic_state':direct_state,'model_requested_DONE':done_by_model,
        'gate_trace':decisions,'fallback':fallback_report,
        'elapsed_ms':round(1000*(time.perf_counter()-started),2),
        'token_usage':getattr(planner,'token_usage',None),
        'agent_generated_cypher':False,'oracle_matched_read_rows':fixture_rows_match,
    }


def execute(g03_dir: Path, *, c_dir:Path=DEFAULT_C,b_dir:Path=DEFAULT_B,
            model:str|None=None,case:str|None=None,planner_kind:str='scripted'):
    c,b,g03,templates,oracle = load_context(g03_dir,c_dir,b_dir)
    if planner_kind not in {'scripted','ollama'}:
        raise GateError('PLANNER_NOT_ALLOWED')
    if planner_kind=='ollama' and not model:
        raise GateError('MODEL_REQUIRED')
    if case and case not in c.QUESTIONS:
        raise GateError('CASE_NOT_ALLOWED')
    cases = [case] if case else sorted(c.QUESTIONS)
    backend = b.OfflineOracleBackend(oracle)
    report = {'protocol':PROTOCOL,'status':'G04D_OFFLINE_EXPERIMENT','mode':'offline',
              'model':model if planner_kind=='ollama' else None,
              'planner':planner_kind,'scripted_is_not_agent':planner_kind=='scripted',
              'g03_public_contract_supervision':True,'benchmark_gold_in_model_prompt':False,
              'model_generated_cypher':False,'relate_live':False,
              'cases':[]}
    for case_id in cases:
        if planner_kind=='ollama':
            planner = c.OllamaLocalPlanner(model)
        else:
            planner = SequencePlanner([c.TEMPLATE_TO_ALIAS[x] for x in g03.CASES[case_id][1]])
        report['cases'].append(investigate(c,b,g03,templates,oracle,case_id,planner,
                                           planner_kind=planner_kind,backend=backend))
    report['summary'] = summarize(report['cases'])
    if planner_kind=='scripted':
        report['status'] = 'G04D_SCRIPTED_GATE_CONTROL_PASS' if report['summary']['gate_assisted']==len(cases) else 'G04D_SCRIPTED_GATE_CONTROL_NO_GO'
    else:
        report['status']='G04D_OLLAMA_OFFLINE_RECORDED'
    return report


def summarize(rows):
    return {'trajectories':len(rows),
            'model_direct_done':sum(r['model_done_valid'] for r in rows),
            'gate_assisted':sum(r['gate_assisted_stop'] for r in rows),
            'no_go':sum(r['status']=='NO_GO' for r in rows),
            'fallback_invoked':sum(r['fallback'] is not None for r in rows),
            'required_covered':sum(r['required_covered'] for r in rows),
            'required_total':sum(r['required_total'] for r in rows),
            'planner_queries':sum(r['queries_by_planner'] for r in rows),
            'distractors':sum(r['distractor_queries'] for r in rows)}


def historical_replay(g03_dir:Path, archive:Path, *, c_dir:Path=DEFAULT_C,b_dir:Path=DEFAULT_B):
    """Counterfactual replay of selected IDs, NOT model rerun or causal proof.

    Model might choose a different action after gate changes the trajectory;
    this replay only examines whether recorded selected queries suffice for a gate.
    """
    c,b,g03,templates,oracle=load_context(g03_dir,c_dir,b_dir)
    rows=[]
    with zipfile.ZipFile(archive) as z:
        names=z.namelist()
        if not names or len(names)>100 or any(not name.endswith('.json') or '/' in name or '\\' in name for name in names):
            raise GateError('HISTORICAL_ARCHIVE_NOT_ALLOWLISTED')
        for name in sorted(names):
            if z.getinfo(name).file_size>262144:
                raise GateError('HISTORICAL_JSON_TOO_LARGE')
            item=json.loads(z.read(name).decode('utf-8-sig'))
            if item.get('protocol')!='WPS-RELATE-LAB004-G04C-BOUNDED-AGENT-0.1' or item.get('mode')!='offline' or len(item.get('cases',[]))!=1:
                raise GateError('HISTORICAL_CONTRACT_MISMATCH')
            old=item['cases'][0]
            if old['case'] not in c.QUESTIONS or item.get('model') not in ('gemma3:4b','gemma3:12b','phi4-mini:3.8b-q4_K_M'):
                raise GateError('HISTORICAL_UNEXPECTED_MODEL_OR_CASE')
            recorded=old.get('selected_aliases')
            if not isinstance(recorded,list) or not recorded or len(recorded)>c.MAX_QUERY_CALLS or any(x not in c.ALIAS_TO_TEMPLATE for x in recorded) or len(set(recorded))!=len(recorded):
                raise GateError('HISTORICAL_ALIASES_INVALID')
            sim=investigate(c,b,g03,templates,oracle,old['case'],SequencePlanner(recorded),planner_kind='replay',fallback=False)
            rows.append({'file':name,'model':item['model'],'case':old['case'],
                         'historical_discovery_pass':old['agent_discovery_pass'],
                         'historical_selected_aliases':recorded,
                         'replay_gate_assisted':sim['gate_assisted_stop'],
                         'replay_stop_after_queries':sim['queries_by_planner'],
                         'replay_status':sim['status'],
                         'replay_is_counterfactual_not_agent_run':True})
    pairs={(r['model'],r['case']) for r in rows}
    if len(pairs)!=len(rows):
        raise GateError('HISTORICAL_DUPLICATE_CASE_MODEL')
    return {'protocol':PROTOCOL,'kind':'RETROSPECTIVE_SELECTED_ID_REPLAY_ONLY',
            'not_new_llm_runs':True,'g03_contract_supervision':True,
            'source_archive_sha256':hashlib.sha256(archive.read_bytes()).hexdigest(),
            'cases':rows,
            'summary':{'trajectories':len(rows),'counterfactual_gate_stops':sum(r['replay_gate_assisted'] for r in rows),
                       'historical_direct_discovery_pass':sum(r['historical_discovery_pass'] for r in rows)}}


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('action',choices=['preflight','run','replay'])
    p.add_argument('--g03',type=Path,default=Path(os.environ.get('G04_G03_DIR','')))
    p.add_argument('--g04b',type=Path,default=DEFAULT_B)
    p.add_argument('--g04c',type=Path,default=DEFAULT_C)
    p.add_argument('--case',choices=[f'S{i:02d}' for i in range(1,10)])
    p.add_argument('--model')
    p.add_argument('--planner',choices=['scripted','ollama'],default='scripted')
    p.add_argument('--archive',type=Path)
    p.add_argument('--json',action='store_true')
    args=p.parse_args()
    try:
        if not args.g03.is_dir():
            raise GateError('G03_DIR_NOT_FOUND')
        if args.action=='preflight':
            c,b,g03,templates,oracle=load_context(args.g03,args.g04c,args.g04b)
            report={'protocol':PROTOCOL,'status':'G04D_PREFLIGHT_PASS_NO_QUERY',
                    'g04c_frozen_sha256':C_SHA,'public_contract_cases':len(g03.CASES),
                    'pinned_templates':len(templates),'relate_live':False}
        elif args.action=='replay':
            if not args.archive or not args.archive.is_file():raise GateError('ARCHIVE_REQUIRED')
            report=historical_replay(args.g03,args.archive,c_dir=args.g04c,b_dir=args.g04b)
        else:
            report=execute(args.g03,c_dir=args.g04c,b_dir=args.g04b,model=args.model,
                           case=args.case,planner_kind=args.planner)
        if args.json:
            print(json.dumps(report,ensure_ascii=False,indent=2))
        else:
            if 'cases' in report:
                for row in report['cases']:
                    if args.action=='replay':
                        print(f"{row['case']} {row['model']}: replay_stop={row['replay_gate_assisted']} queries={row['replay_stop_after_queries']}")
                    else:
                        print(f"{row['case']}: {row['status']} | planner_queries={row['queries_by_planner']} | fallback={row['fallback'] is not None}")
            print(report.get('status',report.get('kind'))+' | '+json.dumps(report.get('summary',{}),ensure_ascii=False))
        if report.get('status','').endswith('NO_GO'):
            sys.exit(1)
    except (GateError,OSError,ValueError,zipfile.BadZipFile) as exc:
        print('G04D_STOP: '+str(exc) if isinstance(exc,GateError) else 'G04D_STOP: INPUT_OR_FILESYSTEM_ERROR',file=sys.stderr)
        sys.exit(1)

if __name__=='__main__':
    main()
