#!/usr/bin/env python3
"""G04-B: deterministic orchestration delegating semantics to the original G03.

Offline reference or explicitly authorized Relate read-only use, synthetic only.
No LLM, WPF, scanner, or arbitrary Cypher. Does not write into G03.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import sys
import types
from typing import Any, Protocol

HERE = Path(__file__).resolve().parent
SOURCE_HASHES = HERE/'G03-UPLOADED-SOURCE-HASHES.json'
PROTOCOL = 'WPS-RELATE-LAB004-G04B-CONTRACT-ADAPTER-0.1'

# Fixed routing intents. G03's CASES and decision() remain the authority.
INTENTS = {
    'path_text_correlation': 'S01',
    'signature_review': 'S02',
    'review_reason': 'S03',
    'collection_status': 'S04',
    'physical_file_identity': 'S05',
    'orphan_provenance': 'S06',
    'conflicting_observations': 'S07',
    'fanout_cardinality': 'S08',
    'bounded_cycle': 'S09',
}
MAX_ROWS_PER_TEMPLATE = 8
MAX_TEMPLATES_PER_CASE = 2
MAX_TOTAL_ROWS_PER_CASE = 16
MAX_CASES = 9
ALLOWED_STATES = frozenset({'SUPPORTED_LIMITED', 'ABSTAIN_IDENTITY', 'ABSTAIN_PROVENANCE',
                             'CONFLICTED', 'SUPPORTED_WITH_TRUNCATION', 'SUPPORTED_BOUNDED',
                             'ABSTAIN_MISSING', 'REJECT_UNSUPPORTED', 'REJECT_MALFORMED'})

class ContractStop(Exception):
    pass

class QueryBackend(Protocol):
    def fetch(self, template_id:str, *, query:str, case_id:str) -> list[dict[str,Any]]:
        """Read exact catalog query only. Backend exposes no write operation."""

def digest(p:Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()

def canon(x:Any) -> str:
    return json.dumps(x,sort_keys=True,separators=(',',':'),ensure_ascii=False)

def verify_source(g03_dir:Path) -> None:
    """Pin uploaded G03 source bytes before executing its Python module."""
    expected=json.loads(SOURCE_HASHES.read_text(encoding='utf-8'))
    if len(expected)!=13 or any(not isinstance(v,str) or len(v)!=64 for v in expected.values()):
        raise ContractStop('G03_SOURCE_MANIFEST_INVALID')
    for relative,sha in expected.items():
        target=g03_dir.joinpath(*relative.split('/'))
        if not target.is_file() or digest(target)!=sha:
            raise ContractStop('G03_UPLOADED_SOURCE_HASH_MISMATCH')
    # These pins are source-specific. Separately, G03 itself validates original query pins.

def load_g03(g03_dir:Path):
    g03_dir=g03_dir.resolve(strict=True)
    verify_source(g03_dir)
    # Compile pinned source only; no importlib bytecode cache in the original G03 directory.
    script=g03_dir/'lab004_g03.py'
    module=types.ModuleType('g03_canonical_contract')
    module.__file__=str(script)
    module.__dict__['__name__']='g03_canonical_contract'
    exec(compile(script.read_bytes(),str(script),'exec'),module.__dict__)
    templates=module.check_templates()  # Original G03 pins, query shape and allowlist.
    graph=module.graph()  # Original G03 graph SHA and cardinality.
    expected=module.oracle(graph)
    if len(module.CASES)!=MAX_CASES or len(templates)!=11 or set(expected)!=set(templates):
        raise ContractStop('G03_CONTRACT_MATRIX_MISMATCH')
    if set(INTENTS.values())!=set(module.CASES):
        raise ContractStop('G03_CASE_ROUTE_MATRIX_MISMATCH')
    return module,templates,expected

class OfflineOracleBackend:
    """Strictly synthetic rows computed by the ORIGINAL G03 oracle, no Relate call."""
    def __init__(self, rows:dict[str,list[dict[str,Any]]]):
        self.rows=rows
        self.calls:list[tuple[str,str]]=[]
    def fetch(self,template_id:str,*,query:str,case_id:str)->list[dict[str,Any]]:
        self.calls.append((case_id,template_id))
        return json.loads(json.dumps(self.rows[template_id]))

class LiveReadOnlyBackend:
    """Executes only the pinned G03 query via its original read-only subprocess code."""
    def __init__(self, g03_module):
        self.g03=g03_module
        self.calls:list[tuple[str,str]]=[]
    def fetch(self,template_id:str,*,query:str,case_id:str)->list[dict[str,Any]]:
        self.calls.append((case_id,template_id))
        return self.g03.run_query(query)

def result(case_id:str,state:str,code:str,templates:tuple[str,...]=(),rows:dict|None=None,refs:tuple[str,...]=()):
    return {'case':case_id,'execution_state':state,'semantic_decision':code if state!='REJECTED' else None,
            'reason_code':code if state=='REJECTED' else None, 'templates':list(templates),
            'row_counts':{k:len(v) for k,v in (rows or {}).items()},
            'source_pointers':list(refs)}

def investigate(g03,templates:dict[str,str],case_id:str,backend:QueryBackend,
                *,strict_live_reference:dict[str,list[dict[str,Any]]]|None=None):
    """No trust in backend's decisions; call G03 decision() on bounded raw rows."""
    if not isinstance(case_id,str) or case_id not in g03.CASES:
        return result(str(case_id)[:100],'REJECTED','CASE_NOT_ALLOWLISTED')
    needed=tuple(g03.CASES[case_id][1]); rows:dict[str,list[dict[str,Any]]]={}
    if not (0<len(needed)<=MAX_TEMPLATES_PER_CASE) or any(t not in templates for t in needed):
        return result(case_id,'REJECTED','TEMPLATE_ALLOWLIST_VIOLATION')
    try:
        for template in needed:
            values=backend.fetch(template,query=templates[template],case_id=case_id)
            if not isinstance(values,list) or len(values)>MAX_ROWS_PER_TEMPLATE:
                raise ContractStop('TEMPLATE_ROWS_INVALID_OR_OVER_LIMIT')
            if not all(isinstance(r,dict) for r in values):
                raise ContractStop('TEMPLATE_ROW_SCHEMA_INVALID')
            rows[template]=values
        if sum(len(r) for r in rows.values())>MAX_TOTAL_ROWS_PER_CASE:
            raise ContractStop('TOTAL_ROW_LIMIT_EXCEEDED')
        if strict_live_reference is not None:
            for template in needed:
                if canon(rows[template])!=canon(strict_live_reference[template]):
                    raise ContractStop('G03_LIVE_QUERY_REFERENCE_MISMATCH')
        state=g03.decision(case_id,rows)   # Canonical G03, not the old G04-A evaluator.
        if state not in ALLOWED_STATES:
            raise ContractStop('G03_SEMANTIC_STATE_UNRECOGNIZED')
        if state.startswith('REJECT_'):
            return result(case_id,'REJECTED',state,needed,rows)
        outcome='ABSTAINED' if state.startswith('ABSTAIN_') else 'COMPLETE'
        refs=sorted({v for values in rows.values() for r in values for key,v in r.items()
                     if (key=='source_pointer' or 'pointer' in key) and
                     isinstance(v,str) and v.startswith('/') and len(v)>1})
        return result(case_id,outcome,state,needed,rows,tuple(refs))
    except ContractStop as e:
        return result(case_id,'REJECTED',str(e),needed,rows)
    except Exception:
        # Never echo host path, subprocess output or untrusted errors.
        return result(case_id,'REJECTED','BACKEND_OR_CONTRACT_ERROR',needed,rows)

def verify_graph_readonly(g03, expected_graph, before_hash):
    """Equivalent full logical graph comparison to G03.run(), without output write."""
    nodes=g03.run_query('MATCH (n) RETURN n.id AS id, labels(n) AS labels, properties(n) AS props ORDER BY id LIMIT 64')
    edges=g03.run_query('MATCH (a)-[r]->(b) RETURN a.id AS source, b.id AS target, type(r) AS type, properties(r) AS props ORDER BY source, type, target LIMIT 64')
    try:
        actual_nodes=[{'id':x['id'],'label':x['labels'][0],'props':x['props']} for x in nodes]
        actual_edges=[{'source':x['source'],'target':x['target'],'type':x['type'],'props':x['props']} for x in edges]
    except (KeyError,IndexError,TypeError) as exc:
        raise ContractStop('G03_LIVE_GRAPH_ENVELOPE_INVALID') from exc
    if sorted(map(canon,actual_nodes))!=sorted(map(canon,expected_graph['nodes'])):
        raise ContractStop('G03_LIVE_GRAPH_NODES_MISMATCH')
    if sorted(map(canon,actual_edges))!=sorted(map(canon,expected_graph['edges'])):
        raise ContractStop('G03_LIVE_GRAPH_EDGES_MISMATCH')
    if g03.digest(g03.DB)!=before_hash or g03.digest(g03.ORIGINAL_DB)!=g03.ORIGINAL_DB_SHA:
        raise ContractStop('G03_LIVE_DB_CHANGED')

def execute(g03_dir:Path, mode:str, *, allow_live:bool=False, intent:str|None=None):
    if intent is not None and intent not in INTENTS:
        raise ContractStop('INTENT_NOT_ALLOWLISTED')
    g03,templates,oracle=load_g03(g03_dir)
    selected_cases=list(g03.CASES) if intent is None else [INTENTS[intent]]
    report={'protocol':PROTOCOL,'execution_kind':'G04B_'+mode.upper(),
            'g03_original_decision_delegated':True,
            'original_query_pins_verified':True,
            'g03_source_matches_uploaded_snapshot':True,
            'live_relate':False,'agent_executed':False,'wpf_integrated':False,
            'cases':[], 'selected_intent':intent}
    if mode=='preflight':
        before=g03.verify_files()
        report['g02_database_initial_sha256']=before
        report['status']='G04B_PREFLIGHT_PASS_NO_QUERY'
        return report
    if mode=='offline':
        backend=OfflineOracleBackend(oracle)
    elif mode=='live':
        if not allow_live:raise ContractStop('EXPLICIT_LIVE_READONLY_ACK_REQUIRED')
        before=g03.verify_files()
        graph=g03.graph()
        verify_graph_readonly(g03,graph,before)
        backend=LiveReadOnlyBackend(g03)
    else:raise ContractStop('UNKNOWN_MODE')
    for case in selected_cases:
        decision=investigate(g03,templates,case,backend,
                             strict_live_reference=oracle if mode=='live' else None)
        report['cases'].append(decision)
        if mode=='live':
            if g03.digest(g03.DB)!=before or g03.digest(g03.ORIGINAL_DB)!=g03.ORIGINAL_DB_SHA:
                raise ContractStop('G03_LIVE_DB_CHANGED')
    pass_count=sum(c['semantic_decision']==g03.CASES[c['case']][2] and
                   c['execution_state']!='REJECTED' for c in report['cases'])
    report['semantic_contracts_passed']=pass_count
    report['semantic_contracts_total']=len(selected_cases)
    report['templates_total']=len(templates)
    report['template_calls']=len(backend.calls)
    report['case_row_counts']={c['case']:c['row_counts'] for c in report['cases']}
    if mode=='live':
        if g03.digest(g03.DB)!=before or g03.digest(g03.ORIGINAL_DB)!=g03.ORIGINAL_DB_SHA:
            raise ContractStop('G03_LIVE_DB_CHANGED')
        report['g02_database_sha256_before_after']=before
        report['live_relate']=True
    expected_calls=sum(len(g03.CASES[c][1]) for c in selected_cases)
    report['status']=('G04B_'+mode.upper()+'_CONTRACT_PASS' if pass_count==len(selected_cases)
                     and len(backend.calls)==expected_calls else 'G04B_CONTRACT_NO_GO')
    return report

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('mode',choices=['offline','preflight','live'])
    p.add_argument('--g03',type=Path,default=Path(os.environ.get('G04_G03_DIR',str(HERE/'test_assets'/'g03_uploaded_snapshot'))))
    p.add_argument('--allow-live-read-only',action='store_true',help='Required to call Relate CLI for bounded read-only queries.')
    p.add_argument('--json',action='store_true')
    p.add_argument('--intent',choices=sorted(INTENTS),help='Run one allowlisted investigation intent (otherwise all nine G03 cases).')
    args=p.parse_args()
    try:
        report=execute(args.g03,args.mode,allow_live=args.allow_live_read_only,intent=args.intent)
        if args.json:print(json.dumps(report,indent=2,ensure_ascii=False))
        else:
            for c in report.get('cases',[]):
                print(f"{c['case']}: {c['execution_state']} | {c['semantic_decision'] or c['reason_code']} | templates={','.join(c['templates'])}")
            print(report['status']+' | '+str(report.get('semantic_contracts_passed','-'))+'/'+str(report.get('semantic_contracts_total','-'))+' contracts')
        if 'NO_GO' in report['status']:sys.exit(1)
    except (ContractStop,OSError,ValueError,KeyError,AttributeError) as exc:
        # Do not echo sensitive or absolute local paths in exceptions.
        error=str(exc)
        if not error.isupper() or len(error)>100:error='G04B_PREFLIGHT_STOP'
        print('G04B_STOP: '+error,file=sys.stderr)
        sys.exit(1)

if __name__=='__main__':main()
