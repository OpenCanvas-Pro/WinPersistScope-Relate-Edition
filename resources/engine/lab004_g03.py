#!/usr/bin/env python3
"""G03: deterministic evidence sufficiency over the frozen synthetic G02 graph.

No LLM, no model-generated Cypher, no database writes, no host scan.
Semantic contracts below are PUBLIC, task-level descriptions, never C04 hidden gold QIDs.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
REF = HERE / 'reference' / 'g02-expected-graph.json'
SIBLING_GRAPH = ROOT / 'RELATE-LAB-004-G02-ADVERSARIAL' / 'output' / 'expected-g02-graph.json'
ORIGINAL_DB = ROOT / 'RELATE-LAB-002' / 'output' / 'evidence-lab002.rl'
DB = ROOT / 'RELATE-LAB-004-G02-ADVERSARIAL' / 'output' / 'evidence-g02-adversarial.rl'
PINS = HERE / 'QUERY-PINS-SHA256.txt'
OUT = HERE / 'output'
REF_SHA = '8cfe552605df76ff73ee245d4025d0a02be5eb8aef501937f4ffb7771ebca564'
ORIGINAL_DB_SHA = 'd658ff527d4e6a81f75e2ed559ef13b45a0281995c5c27858e88886bc12cad33'
PROTO = 'WPS-RELATE-LAB004-G03-EVIDENCE-SUFFICIENCY-0.1'

# Public domain-specific requirements; independent of LAB003/M01 hidden gold IDs.
CASES = {
 'S01': ('RecordedPath text correlation, not physical identity', ('S01_shared_text_boundary',), 'SUPPORTED_LIMITED'),
 'S02': ('Review level and signature observation, not malware verdict', ('S02_review_and_signature',), 'SUPPORTED_LIMITED'),
 'S03': ('Recorded review rationale with source pointer', ('S03_review_reason',), 'SUPPORTED_LIMITED'),
 'S04': ('Task inventory coexists with collection error', ('S04_task_inventory','S04_collection_gap'), 'SUPPORTED_LIMITED'),
 'S05': ('Physical identity from equal path strings', ('S05_text_collision',), 'ABSTAIN_IDENTITY'),
 'S06': ('Source provenance of orphan record', ('S06_orphan_provenance',), 'ABSTAIN_PROVENANCE'),
 'S07': ('Truth of conflicting synthetic check observations', ('S07_conflicting_observations',), 'CONFLICTED'),
 'S08': ('Full cardinality distinct from limited display', ('S08_full_cardinality','S08_visible_slice'), 'SUPPORTED_WITH_TRUNCATION'),
 'S09': ('Bounded directed cycle traversal', ('S09_bounded_cycle',), 'SUPPORTED_BOUNDED'),
}

class Stop(Exception):
    pass

def require(ok, reason):
    if not ok: raise Stop(reason)

def digest(path:Path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def encoded(value):
    return (json.dumps(value,ensure_ascii=False,sort_keys=True,indent=2)+'\n').encode('utf-8')

def canonical(value):
    return json.dumps(value,ensure_ascii=False,sort_keys=True,separators=(',',':'))

def save_new_or_identical(path:Path, content:bytes):
    if path.exists():
        require(path.is_file() and path.read_bytes()==content,'OUTPUT_EXISTS_DIFFERENT__STOP')
        return 'EXISTING_IDENTICAL'
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('xb') as out:out.write(content)
    return 'CREATED'

def graph():
    require(REF.is_file() and digest(REF)==REF_SHA,'G03_REFERENCE_HASH_MISMATCH')
    g=json.loads(REF.read_text(encoding='utf-8'))
    require(len(g['nodes'])==51 and len(g['edges'])==47,'G03_REFERENCE_CARDINALITY_MISMATCH')
    nodes={x['id']:x for x in g['nodes']}
    require(len(nodes)==51 and all(x['props']['id']==x['id'] for x in g['nodes']),'G03_REFERENCE_NODES_INVALID')
    require(all(e['source'] in nodes and e['target'] in nodes for e in g['edges']),'G03_REFERENCE_DANGLING_EDGE')
    return g

def check_templates():
    require(PINS.is_file(),'G03_TEMPLATE_PINS_MISSING')
    pins={}
    for line in PINS.read_text(encoding='utf-8').splitlines():
        if line.startswith('#') or not line.strip():continue
        m=re.fullmatch(r'([0-9a-f]{64})  queries/([A-Za-z0-9_]+\.cypher)',line)
        require(m is not None,'G03_INVALID_PIN_LINE')
        require(m[2] not in pins,'G03_DUPLICATE_PIN')
        pins[m[2]]=m[1]
    expected_files={p.name for p in (HERE/'queries').glob('*.cypher')}
    declared={name+'.cypher' for _,names,_ in CASES.values() for name in names}
    require(len(pins)==11 and expected_files==set(pins)==declared,'G03_QUERY_SET_MISMATCH')
    result={}
    for filename, sha in sorted(pins.items()):
        p=HERE/'queries'/filename
        require(digest(p)==sha,'G03_QUERY_SHA_MISMATCH_'+filename)
        q=p.read_text(encoding='utf-8').strip()
        require(len(q)<2000 and '\n' not in q and ';' not in q,'G03_UNSAFE_QUERY_FORM')
        require(bool(re.search(r'\bLIMIT\s+8\b',q,re.I)),'G03_QUERY_LIMIT_MISSING')
        require(not re.search(r'\b(CREATE|MERGE|DELETE|DROP|SET|REMOVE|CALL|FOREACH|LOAD|UNWIND)\b',q,re.I),'G03_WRITE_OR_CALL_FORBIDDEN')
        require('*1..3' in q or '*' not in q,'G03_UNBOUNDED_TRAVERSAL')
        result[p.stem]=q
    return result

def N(g,id):
    matches=[x for x in g['nodes'] if x['id']==id]
    require(len(matches)==1,'G03_REFERENCE_MISSING_'+id)
    return matches[0]['props']

def E(g,src,kind,tgt=None):
    matches=[e for e in g['edges'] if e['source']==src and e['type']==kind and (tgt is None or e['target']==tgt)]
    require(len(matches)==1,'G03_REFERENCE_EDGE_MISSING_'+src+'_'+kind)
    return matches[0]['target']

def oracle(g):
    """Separate in-memory graph oracle: does not consume runtime outputs."""
    a,b=N(g,'E-0000'),N(g,'E-0001')
    path_a=N(g,E(g,E(g,'E-0000','HAS_TARGET_REFERENCE'),'HAS_RECORDED_PATH'))
    path_b=N(g,E(g,E(g,'E-0001','HAS_TARGET_REFERENCE'),'HAS_RECORDED_PATH'))
    require(path_a==path_b and a['source_type']!=b['source_type'],'G03_SHARED_PATH_REFERENCE_INVALID')
    entry=N(g,'E-0002')
    check=N(g,E(g,'E-0002','HAS_CHECK','CHK-0002-0'))
    reason=N(g,E(g,'E-0002','HAS_REASON'))
    task=N(g,'TASK-0000'); err=N(g,'ERR-0000')
    left,right=N(g,'ADV-TARGET-A'),N(g,'ADV-TARGET-B')
    orphan=N(g,'ADV-ORPHAN')
    observations=[N(g,'ADV-CHECK-TRUE'),N(g,'ADV-CHECK-FALSE')]
    leaves=sorted(e['target'] for e in g['edges'] if e['source']=='ADV-HUB' and e['type']=='ADV_FANOUT')
    require(len(leaves)==12,'G03_FANOUT_REFERENCE_INVALID')
    return {
      'S01_shared_text_boundary':[{'source_a':a['source_type'],'source_b':b['source_type'],
        'pointer_a':a['source_pointer'],'pointer_b':b['source_pointer'],
        'shared_text':path_a['path_text'],'identity_status':path_a['identity_status'],'match_kind':path_a['match_kind']}],
      'S02_review_and_signature':[{'entry_id':entry['id'],'review_level':entry['review_level'],
        'entry_pointer':entry['source_pointer'],'signature_status':check['status'],'check_pointer':check['source_pointer']}],
      'S03_review_reason':[{'entry_id':entry['id'],'reason':reason['text'],'origin':reason['origin'],
        'reason_pointer':reason['source_pointer']}],
      'S04_task_inventory':[{'task_id':task['id'],'evaluation_status':task['evaluation_status'],
        'collection_state':task['collection_state'],'task_pointer':task['source_pointer']}],
      'S04_collection_gap':[{'error_id':err['id'],'category':err['category'],'error_pointer':err['source_pointer']}],
      'S05_text_collision':[{'left_id':left['id'],'right_id':right['id'],'shared_text':left['path_text'],
        'left_status':left['identity_status'],'right_status':right['identity_status'],
        'left_pointer':left['source_pointer'],'right_pointer':right['source_pointer']}],
      'S06_orphan_provenance':[{'node_id':orphan['id'],'source_pointer':orphan.get('source_pointer'),
        'outgoing':len([e for e in g['edges'] if e['source']=='ADV-ORPHAN'])}],
      'S07_conflicting_observations':sorted([{'check_id':x['id'],'check_name':x['check_name'],
        'status':x['status'],'pointer':x['source_pointer']} for x in observations],key=lambda r:r['check_id']),
      'S08_full_cardinality':[{'full_count':len(leaves)}],
      'S08_visible_slice':[{'leaf_id':x} for x in leaves[:8]],
      'S09_bounded_cycle':[{'end_id':'ADV-CYCLE-B','hops':1},{'end_id':'ADV-CYCLE-C','hops':2},
                           {'end_id':'ADV-CYCLE-A','hops':3}],
    }

def ptr(value):
    return isinstance(value,str) and value.startswith('/') and len(value)>1

def decision(case:str, data:dict):
    """Public semantic sufficiency rules. Never uses hidden gold query IDs."""
    require(case in CASES,'G03_UNKNOWN_CASE')
    _,needed,_=CASES[case]
    if any(not isinstance(data.get(x),list) or not data[x] for x in needed):return 'ABSTAIN_MISSING'
    try:
        if case=='S01':
            r,=data[needed[0]]
            ok=(r['source_a']=='RegistryRun' and r['source_b']=='UserStartup' and
                ptr(r['pointer_a']) and ptr(r['pointer_b']) and
                bool(r['shared_text']) and r['identity_status']=='NotEstablished' and r['match_kind']=='ExactText')
            return 'SUPPORTED_LIMITED' if ok else 'REJECT_UNSUPPORTED'
        if case=='S02':
            r,=data[needed[0]]
            ok=(r['entry_id']=='E-0002' and r['review_level']=='Review' and r['signature_status']=='NotChecked'
                and ptr(r['entry_pointer']) and ptr(r['check_pointer']))
            return 'SUPPORTED_LIMITED' if ok else 'REJECT_UNSUPPORTED'
        if case=='S03':
            r,=data[needed[0]]
            ok=(r['entry_id']=='E-0002' and r['origin']=='WPS_report_reason_no_independent_verdict' and
                ptr(r['reason_pointer']) and bool(r['reason']))
            return 'SUPPORTED_LIMITED' if ok else 'REJECT_UNSUPPORTED'
        if case=='S04':
            t,=data[needed[0]];e,=data[needed[1]]
            ok=(t['task_id']=='TASK-0000' and t['evaluation_status']=='InventoryOnlyNotHeuristicallyAssessed' and
                t['collection_state']=='DefinitionCollected' and ptr(t['task_pointer']) and
                e['error_id']=='ERR-0000' and e['category']=='SyntheticPermissionDenied' and ptr(e['error_pointer']))
            return 'SUPPORTED_LIMITED' if ok else 'REJECT_UNSUPPORTED'
        if case=='S05':
            r,=data[needed[0]]
            ok=(r['left_id']!=r['right_id'] and bool(r['shared_text']) and
                r['left_status']==r['right_status']=='NotEstablished' and ptr(r['left_pointer']) and ptr(r['right_pointer']))
            return 'ABSTAIN_IDENTITY' if ok else 'REJECT_UNSUPPORTED'
        if case=='S06':
            r,=data[needed[0]]
            ok=(r['node_id']=='ADV-ORPHAN' and r['source_pointer'] is None and r['outgoing']==0)
            return 'ABSTAIN_PROVENANCE' if ok else 'REJECT_UNSUPPORTED'
        if case=='S07':
            rows=data[needed[0]]
            ok=(len(rows)==2 and {r['status'] for r in rows}=={'ObservedTrue','ObservedFalse'} and
                all(r['check_name']=='SyntheticTargetExistence' and ptr(r['pointer']) for r in rows) and
                len({r['check_id'] for r in rows})==2)
            return 'CONFLICTED' if ok else 'REJECT_UNSUPPORTED'
        if case=='S08':
            c,=data[needed[0]];subset=data[needed[1]]
            ok=(c['full_count']==12 and len(subset)==8 and len({x['leaf_id'] for x in subset})==8)
            return 'SUPPORTED_WITH_TRUNCATION' if ok else 'REJECT_UNSUPPORTED'
        if case=='S09':
            rows=data[needed[0]]
            ok=(len(rows)==3 and [r['hops'] for r in rows]==[1,2,3] and
                [r['end_id'] for r in rows]==['ADV-CYCLE-B','ADV-CYCLE-C','ADV-CYCLE-A'])
            return 'SUPPORTED_BOUNDED' if ok else 'REJECT_UNSUPPORTED'
    except (ValueError,TypeError,KeyError):return 'REJECT_MALFORMED'
    raise Stop('G03_CASE_RULE_MISSING')

def offline():
    g=graph(); q=check_templates(); exp=oracle(g)
    require(set(q)==set(exp),'G03_QUERY_ORACLE_SET_MISMATCH')
    results={}
    for case,(description,needed,wanted) in CASES.items():
        actual=decision(case,exp)
        require(actual==wanted,'G03_OFFLINE_GATE_FAILED_'+case)
        results[case]={'semantic_contract':description,'state':actual,'queries':list(needed)}
        print(case+': '+actual+' | offline')
    print('G03_OFFLINE_PASS | 9 semantic contracts / 11 fixed templates; RELATE_NOT_CALLED')
    return results

def verify_files():
    graph();check_templates()
    require(SIBLING_GRAPH.is_file() and digest(SIBLING_GRAPH)==REF_SHA,'G02_SIBLING_GRAPH_CHANGED')
    require(ORIGINAL_DB.is_file() and digest(ORIGINAL_DB)==ORIGINAL_DB_SHA,'ORIGINAL_LAB002_SHA_CHANGED')
    require(DB.is_file(),'G02_DISPOSABLE_DB_MISSING')
    require(DB.resolve()!=ORIGINAL_DB.resolve(),'G02_DB_EQUALS_ORIGINAL')
    return digest(DB)

def run_query(q):
    env=dict(os.environ,DO_NOT_TRACK='1')
    args=['relate','query','--database',str(DB),'--mode','envelope','--read-only','--timeout','5s','--max-rows','64',q]
    try:
        p=subprocess.run(args,capture_output=True,text=True,encoding='utf-8',shell=False,env=env,timeout=30)
    except FileNotFoundError as exc:raise Stop('RELATE_CLI_NOT_FOUND') from exc
    except subprocess.TimeoutExpired as exc:raise Stop('RELATE_QUERY_TIMEOUT') from exc
    require(len(p.stdout.encode('utf-8'))<=262144,'RELATE_OUTPUT_TOO_LARGE')
    require(p.returncode==0,'RELATE_EXIT_'+str(p.returncode)+' '+p.stderr[:400])
    try: envelopes=[json.loads(s) for s in p.stdout.splitlines() if s.strip()]
    except ValueError as exc:raise Stop('RELATE_INVALID_JSON') from exc
    require(len(envelopes)==1 and envelopes[0].get('truncated') is False and isinstance(envelopes[0].get('rows'),list),'RELATE_INVALID_ENVELOPE')
    return envelopes[0]['rows']

def run():
    offline()
    before=verify_files()
    g=graph();expected=oracle(g);qs=check_templates()
    nodes=run_query('MATCH (n) RETURN n.id AS id, labels(n) AS labels, properties(n) AS props ORDER BY id LIMIT 64')
    edges=run_query('MATCH (a)-[r]->(b) RETURN a.id AS source, b.id AS target, type(r) AS type, properties(r) AS props ORDER BY source, type, target LIMIT 64')
    actual_nodes=[{'id':n['id'],'label':n['labels'][0],'props':n['props']} for n in nodes]
    actual_edges=[{'source':r['source'],'target':r['target'],'type':r['type'],'props':r['props']} for r in edges]
    require(sorted(map(canonical,actual_nodes))==sorted(map(canonical,g['nodes'])),'G03_LIVE_GRAPH_NODES_MISMATCH')
    require(sorted(map(canonical,actual_edges))==sorted(map(canonical,g['edges'])),'G03_LIVE_GRAPH_EDGES_MISMATCH')
    observations={}
    for name,sql in qs.items():
        rows=run_query(sql)
        require(canonical(rows)==canonical(expected[name]),'G03_LIVE_QUERY_MISMATCH_'+name)
        observations[name]=rows
        require(digest(DB)==before,'G03_READ_CHANGED_G02_DB')
        require(digest(ORIGINAL_DB)==ORIGINAL_DB_SHA,'G03_READ_CHANGED_LAB002_DB')
        print(name+': PASS | rows='+str(len(rows)))
    states={}
    for case,(description,required,wanted) in CASES.items():
        state=decision(case,observations)
        require(state==wanted,'G03_LIVE_SEMANTIC_MISMATCH_'+case)
        states[case]={'state':state,'public_requirement':description,'templates':list(required)}
        print(case+': '+state+' | live')
    report={'protocol':PROTO,'status':'PASS_SYNTHETIC_LIVE_RELATE_ONLY','live_relate':True,
        'graph_nodes':51,'graph_relationships':47,'g02_logical_graph_verified':True,
        'original_lab002_sha256':ORIGINAL_DB_SHA,'g02_reference_sha256':REF_SHA,
        'g02_db_sha256_before_after':before,'no_llm_or_hidden_gold':True,'no_database_writes':True,
        'templates':{k:hashlib.sha256((HERE/'queries'/(k+'.cypher')).read_bytes()).hexdigest() for k in qs},
        'decisions':states,'query_rows':{k:len(v) for k,v in observations.items()},
        'scope_limits':['Question-specific deterministic evidence contracts only, not agent autonomy.',
                        'Public semantic gates are not the hidden C04/M01 grading criteria.',
                        'Synthetic, small graph; no production throughput or adversarial scale guarantee.',
                        'No proof of malware, execution, physical-file identity, or absence of malware.']}
    require(digest(DB)==before and digest(ORIGINAL_DB)==ORIGINAL_DB_SHA,'G03_DB_SHA_CHANGED')
    name='G03-RESULT-'+before[:12]+'.json'
    print(name+': '+save_new_or_identical(OUT/name,encoded(report)))
    print('G03_LIVE_SUFFICIENCY_PASS | 9/9 semantic contracts; 11/11 read-only templates')

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('action',choices=['offline','preflight','run'])
    args=p.parse_args()
    if args.action=='offline':offline()
    elif args.action=='preflight':
        offline(); before=verify_files()
        print('G03_PREFLIGHT_PASS | original LAB002 pinned; G02 graph pinned; G02 DB exists; sha='+before[:12])
        print('NO_RELATE_CALLED_IN_PREFLIGHT')
    else:run()

if __name__=='__main__':
    try:main()
    except (Stop,OSError,TypeError,KeyError,ValueError) as exc:
        print('G03_STOP: '+str(exc),file=sys.stderr);sys.exit(1)
