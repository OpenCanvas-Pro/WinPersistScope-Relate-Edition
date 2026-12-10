#!/usr/bin/env python3
"""G04-E: qualify G04-D on the frozen G02 synthetic Relate graph, read-only."""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import sys
import types

HERE=Path(__file__).resolve().parent
B=HERE.parent/'WPS-Relate-G04B-Contract-Adapter'
C=HERE.parent/'RELATE-LAB-004-G04-C-CONTROLLED-AGENT'
D=HERE.parent/'RELATE-LAB-004-G04-D-SEMANTIC-STOP-GATE'
G03=HERE.parent.parent/'RELATE-LAB-004-G03-SUFFICIENCY'
PROTOCOL='WPS-RELATE-LAB004-G04E-LIVE-SEMANTIC-0.1'
PINS={'g04b_adapter.py':'df3551ad508d3b1748d35cd3c0f46569cfa589cd825bf6036f647279d9e0fda8',
      'G03-UPLOADED-SOURCE-HASHES.json':'2db359cb15266951ffb838a9822746be8ccfec90d5bce45edb6475afcf812e98',
      'g04c_agent.py':'3f8a8ca45d37f96d7b6c4ec300db1dcbf1c352fd844571dee232f1480bf67944',
      'g04d_stop_gate.py':'9880eb0fb3d50120be0877a1e45fa19558713ab5fa8e9f8cf22f9cc25ada7556'}
MODELS=('gemma3:4b','gemma3:12b','phi4-mini:3.8b-q4_K_M')
NODES='MATCH (n) RETURN n.id AS id, labels(n) AS labels, properties(n) AS props ORDER BY id LIMIT 64'
EDGES='MATCH (a)-[r]->(b) RETURN a.id AS source, b.id AS target, type(r) AS type, properties(r) AS props ORDER BY source, type, target LIMIT 64'

class Stop(Exception): pass

def sha(data): return hashlib.sha256(data).hexdigest()
def canon(value): return json.dumps(value,sort_keys=True,separators=(',',':'),ensure_ascii=False)
def check(ok,code):
    if not ok: raise Stop(code)

def pinned_bytes(path):
    check(path.is_file(),'UPSTREAM_FILE_MISSING')
    data=path.read_bytes()
    check(sha(data)==PINS[path.name],'UPSTREAM_PIN_MISMATCH_'+path.name)
    return data

def module(path):
    # Compile exact verified bytes; don't use a stale .pyc cache.
    source=pinned_bytes(path)
    m=types.ModuleType(path.stem+'_g04e_pinned');m.__file__=str(path)
    exec(compile(source,str(path),'exec'),m.__dict__)
    return m

def load_context(g03_dir,b_dir=B,c_dir=C,d_dir=D):
    b_dir,c_dir,d_dir=map(Path,(b_dir,c_dir,d_dir))
    pinned_bytes(b_dir/'G03-UPLOADED-SOURCE-HASHES.json')
    b=module(b_dir/'g04b_adapter.py');c=module(c_dir/'g04c_agent.py');d=module(d_dir/'g04d_stop_gate.py')
    try:
        g,templates,oracle=b.load_g03(Path(g03_dir));c.validate_contract(g,templates)
    except Exception as exc: raise Stop('G03_SOURCE_OR_CONTRACT_INVALID') from exc
    return c,b,d,g,templates,oracle

class Guard:
    """Sticky integrity failure; no further queries after a guard violation."""
    def __init__(self,g,c,templates,oracle):
        self.g,self.c=g,c
        self.templates=dict(templates);self.oracle=json.loads(canon(oracle))
        self.before=None; self.original_before=None;self.after=None; self.original_after=None
        self.failure=None;self.audit=[];self.calls=[];self.graph_checks=[];self.case=None
    def fail(self,code):
        if self.failure is None:self.failure=code
        raise Stop(self.failure)
    def start(self):
        try:
            self.before=self.g.verify_files()
            self.original_before=self.g.digest(self.g.ORIGINAL_DB)
            check(self.original_before==self.g.ORIGINAL_DB_SHA,'ORIGINAL_DB_PIN_MISMATCH')
            self.hash_guard()
        except Exception as exc:
            self.fail(str(exc) if isinstance(exc,Stop) else 'LIVE_FILE_PREFLIGHT_FAILED')
    def hash_guard(self):
        try:
            self.after=self.g.digest(self.g.DB);self.original_after=self.g.digest(self.g.ORIGINAL_DB)
        except Exception:self.fail('DB_HASH_READ_FAILED')
        if self.after!=self.before or self.original_after!=self.original_before:
            self.fail('DATABASE_HASH_CHANGED')
    def query(self,query,*,kind,template=None):
        if self.failure:self.fail(self.failure)
        if self.before is None:self.fail('LIVE_SESSION_NOT_STARTED')
        self.hash_guard()
        record={'kind':kind,'case':self.case if kind=='template' else None,'template':template,
                'query_sha256':sha(query.encode('utf-8')),'status':'ATTEMPTED'}
        self.audit.append(record)
        try:
            rows=self.g.run_query(query)
        except Exception:
            record['status']='QUERY_ERROR';self.fail('RELATE_READ_QUERY_FAILED')
        finally:
            # Even a failing process must not hide a hash change.
            self.hash_guard()
        if not isinstance(rows,list) or not all(isinstance(x,dict) for x in rows):
            record['status']='INVALID_ROWS';self.fail('LIVE_ROW_SCHEMA_INVALID')
        record.update(status='RETURNED',rows=len(rows),rows_sha256=sha(canon(rows).encode('utf-8')))
        return rows,record
    def graph(self,phase):
        expected=self.g.graph()
        nodes,nr=self.query(NODES,kind='graph_nodes')
        # Compare exact labels (not merely the first), full props and edge multiplicity.
        en=[{'id':n['id'],'labels':[n['label']],'props':n['props']} for n in expected['nodes']]
        ee=[{'source':r['source'],'target':r['target'],'type':r['type'],'props':r['props']} for r in expected['edges']]
        if sorted(map(canon,nodes))!=sorted(map(canon,en)):
            nr['status']='MISMATCH';self.fail('LIVE_GRAPH_NODES_MISMATCH')
        nr['status']='VERIFIED'
        edges,er=self.query(EDGES,kind='graph_edges')
        if sorted(map(canon,edges))!=sorted(map(canon,ee)):
            er['status']='MISMATCH';self.fail('LIVE_GRAPH_EDGES_MISMATCH')
        nr['status']=er['status']='VERIFIED'
        self.graph_checks.append({'phase':phase,'nodes':len(nodes),'edges':len(edges),'exact_match':True})
    def fetch(self,template_id,*,query,case_id):
        if self.failure:self.fail(self.failure)
        if case_id!=self.case or case_id not in self.g.CASES:self.fail('CASE_SCOPE_VIOLATION')
        if template_id not in self.templates or query!=self.templates[template_id]:self.fail('QUERY_NOT_PINNED')
        if any(x==(case_id,template_id) for x in self.calls):self.fail('REPEATED_TEMPLATE')
        if sum(x[0]==case_id for x in self.calls)>=self.c.MAX_QUERY_CALLS:self.fail('LIVE_QUERY_BUDGET_EXCEEDED')
        self.calls.append((case_id,template_id))
        rows,rec=self.query(query,kind='template',template=template_id)
        try:rows=self.c.safe_rows(rows)
        except Exception:
            rec['status']='INVALID_ROWS';self.fail('LIVE_ROW_SCHEMA_OR_BOUND_INVALID')
        if canon(rows)!=canon(self.oracle[template_id]):
            rec['status']='MISMATCH';self.fail('LIVE_QUERY_REFERENCE_MISMATCH')
        rec['status']='VERIFIED'
        rec['source_pointers']=sorted({v for r in rows for k,v in r.items() if 'pointer' in k and isinstance(v,str) and v.startswith('/') and len(v)>1})
        return rows
    def finish(self):
        if self.before is not None:
            try:self.hash_guard()
            except Stop:pass
        return {'database_sha256_before':self.before,'database_sha256_after':self.after,
                'original_sha256_before':self.original_before,'original_sha256_after':self.original_after,
                'database_hashes_equal':self.before is not None and self.original_before is not None and self.before==self.after and self.original_before==self.original_after,
                'integrity_failure':self.failure,'graph_checks':self.graph_checks,'query_audit':self.audit,
                'template_attempts':len(self.calls),'graph_query_attempts':sum(x['kind']!='template' for x in self.audit),
                'verified_template_reads':sum(x['kind']=='template' and x['status']=='VERIFIED' for x in self.audit)}

def execute(context,*,action,allow_live=False,planner_kind='scripted',model=None,case=None):
    c,b,d,g,templates,oracle=context
    check(action in ('preflight','run'),'ACTION_INVALID')
    check(planner_kind in ('scripted','ollama'),'PLANNER_INVALID')
    check(case is None or case in g.CASES,'CASE_INVALID')
    if action=='run':
        check(allow_live,'EXPLICIT_LIVE_READONLY_ACK_REQUIRED')
        check((planner_kind=='scripted' and model is None) or (planner_kind=='ollama' and model in MODELS),'MODEL_OR_PLANNER_INVALID')
    guard=Guard(g,c,templates,oracle)
    report={'protocol':PROTOCOL,'status':'G04E_NO_GO','action':action,'planner':planner_kind if action=='run' else None,
            'model':model,'scripted_is_not_agent':planner_kind=='scripted','synthetic_only':True,
            'g03_public_contract_supervision':True,'benchmark_gold_in_model_prompt':False,
            'reference_equality_required':True,'fallback_enabled':False,'model_generated_cypher':False,
            'relate_live':False,'cases':[],'failure_reason':None}
    try:
        guard.start()
        if action=='preflight':
            report['status']='G04E_PREFLIGHT_PASS_NO_QUERY'
        else:
            guard.graph('before')
            for cid in ([case] if case else sorted(g.CASES)):
                guard.case=cid
                p=c.OllamaLocalPlanner(model) if planner_kind=='ollama' else d.SequencePlanner([c.TEMPLATE_TO_ALIAS[k] for k in g.CASES[cid][1]])
                row=d.investigate(c,b,g,templates,oracle,cid,p,planner_kind=planner_kind,backend=guard,fallback=False)
                report['cases'].append(row)
                if guard.failure:raise Stop(guard.failure)
                # Benchmark label used only for post-hoc grading, never in the model prompt.
                check(row['status']=='GATE_ASSISTED_STOP_PASS' and row['stop_state']==g.CASES[cid][2] and row['fallback'] is None and row['oracle_matched_read_rows'], 'CASE_QUALIFICATION_NO_GO')
            guard.graph('after')
            report['status']='G04E_SCRIPTED_LIVE_PASS' if planner_kind=='scripted' else 'G04E_OLLAMA_LIVE_GATE_PASS'
    except Stop as exc:report['failure_reason']=str(exc)
    except Exception:report['failure_reason']='UNEXPECTED_LIVE_OR_CONTRACT_ERROR'
    finally:
        report['integrity']=guard.finish()
        report['relate_live']=bool(guard.audit)
        if guard.failure or not report['integrity']['database_hashes_equal']:
            report['status']='G04E_NO_GO';report['failure_reason']=guard.failure or 'DB_HASH_NOT_VERIFIED'
        report['relate_live_verified']=report['status'] in ('G04E_SCRIPTED_LIVE_PASS','G04E_OLLAMA_LIVE_GATE_PASS')
        report['summary']=d.summarize(report['cases'])
        report['summary']['planned_cases']=0 if action=='preflight' else (1 if case else len(g.CASES))
        report['summary']['completed_cases']=len(report['cases'])
    return report

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('action',choices=['preflight','run']);p.add_argument('--g03',type=Path,default=Path(os.environ.get('G04_G03_DIR',str(G03))))
    p.add_argument('--g04b',type=Path,default=B);p.add_argument('--g04c',type=Path,default=C);p.add_argument('--g04d',type=Path,default=D)
    p.add_argument('--planner',choices=['scripted','ollama'],default='scripted');p.add_argument('--model',choices=MODELS);p.add_argument('--case',choices=[f'S{i:02d}' for i in range(1,10)])
    p.add_argument('--allow-live-read-only',action='store_true');p.add_argument('--json',action='store_true')
    a=p.parse_args()
    try:
        report=execute(load_context(a.g03,a.g04b,a.g04c,a.g04d),action=a.action,allow_live=a.allow_live_read_only,planner_kind=a.planner,model=a.model,case=a.case)
    except Stop as exc:report={'protocol':PROTOCOL,'status':'G04E_NO_GO','failure_reason':str(exc),'relate_live':False}
    except Exception:report={'protocol':PROTOCOL,'status':'G04E_NO_GO','failure_reason':'UPSTREAM_OR_INPUT_ERROR','relate_live':False}
    if a.json: print(json.dumps(report,indent=2,ensure_ascii=False))
    else:
        for row in report.get('cases',[]):print(f"{row['case']}: {row['status']} | {row['stop_state']} | queries={row['queries_by_planner']}")
        print(report['status']+' | '+json.dumps(report.get('summary',{})))
        if report.get('failure_reason'):print('REASON: '+report['failure_reason'])
    return int(report['status']=='G04E_NO_GO')

if __name__=='__main__':sys.exit(main())
