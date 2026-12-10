"""Owning Windows host: trusted UI selection -> grant -> signed worker -> observed exit.

UI selection is a separate host-control channel, not contract-suggestion or an
agent-authorized bridge request. Only fixed Sxx selection is accepted.
"""
import argparse,hashlib,json,msvcrt,os,re,secrets,sys,tempfile,uuid
from pathlib import Path
from jsonschema import Draft202012Validator
from engine_version import qualified_relate
from admission import AdmissionLedger,Snapshot
from delegation import sign
from evidence_binding import canonical,digest
from runtime_workspace import ROOT,profile,read_active,snapshot_of,sha
from windows_lifecycle import run

def error(request_id,op,code,status='FAILED'):
 if not isinstance(request_id,str) or not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]{0,127}',request_id):request_id=None
 if op not in ('preflight','import_corpus','investigate_guided','get_evidence'):op=None
 if request_id is None or op is None:status='REJECTED'
 return {'protocol':'wps.relate.bridge/0.2','messageType':'response','requestId':request_id,'operation':op,'status':status,
         'intent':None,'authorization':None,'result':None,'error':{'code':code,'stage':'Lifecycle' if 'STOP' in code or 'CANCEL' in code or 'DEADLINE' in code else 'Transport','safeMessageKey':'err.bridge','retryable':False}}

def execute(profile_path,selection,*,cancel=None,deadline=480):
 p=profile(profile_path)
 if not isinstance(selection,dict) or set(selection)!={'requestId','operation','contractId'}:raise ValueError('UI_SELECTION_FIELDS_INVALID')
 if not isinstance(selection['requestId'],str) or not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]{0,127}',selection['requestId']):raise ValueError('UI_SELECTION_FIELDS_INVALID')
 op=selection['operation'];rid=selection['requestId'];case=selection['contractId']
 import product_resources as product
 if product.enabled() and op!='preflight':raise ValueError('PRODUCT_OPERATION_REQUIRES_GOVERNED_HOST')
 if op not in ('preflight','import_corpus','investigate_guided'):raise ValueError('OPERATION_NOT_AVAILABLE')
 if op=='investigate_guided' and case not in [f'S{i:02}' for i in range(1,10)]:raise ValueError('CANONICAL_SELECTION_REQUIRED')
 if op!='investigate_guided' and case is not None:raise ValueError('SELECTION_NOT_APPLICABLE')
 lock=(p['workRoot']/'session.lock').open('a+b');lock.seek(0)
 if os.fstat(lock.fileno()).st_size==0:lock.write(b'0');lock.flush()
 lock.seek(0)
 try:
  try:msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
  except OSError:return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'AUTHORIZATION_MISMATCH','REJECTED'),'transport':{'exitCode':None,'reason':'WORKSPACE_BUSY','stopConfirmed':True}}
  try:
   if op=='preflight':
    import subprocess
    version=subprocess.run(['relate','--version'],capture_output=True,text=True,timeout=5,shell=False)
    ollama=subprocess.run(['ollama','--version'],capture_output=True,text=True,timeout=5,shell=False)
    from worker import model_info
    pending=['Clean VM / package / licenses not qualified']
    model_ready=False
    try:model_info(p);model_ready=True
    except Exception:pending.append('Ollama model missing, unavailable, or digest not pinned')
    import product_resources as product
    if product.enabled():
     active=read_active(p)
     product.validate_files(active)
     from runtime_workspace import context_of
     context_of(active)
     pins=True
    else:
     raise ValueError('LEGACY_RESOURCE_MODE_NOT_SUPPORTED')
    return {'protocol':'wps.relate.windows-host/0.1','response':{'protocol':'wps.relate.bridge/0.2','messageType':'response','requestId':rid,'operation':op,'status':'COMPLETE','error':None,
       'result':{'pinsVerified':pins,'ready':pins and model_ready and qualified_relate(version.returncode, version.stdout) and ollama.returncode==0 and not (p['workRoot']/'blocked.json').exists(),
                 'versions':{'python':sys.version.split()[0],'relate':version.stdout.strip().splitlines()[0],'ollama':ollama.stdout.strip() or ollama.stderr.strip()},
                 'capabilities':['preflight','import_corpus','investigate_guided'],'pending':pending,'queryCount':0,'modelCalls':0}},'transport':{'exitCode':None,'reason':'HOST_PREFLIGHT_NO_WORKER','stopConfirmed':True}}
   if (p['workRoot']/'blocked.json').exists():return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'PROCESS_STOP_UNCONFIRMED','STOP_UNCONFIRMED'),'transport':{'exitCode':None,'reason':'SESSION_BLOCKED','stopConfirmed':False}}
   admission_path=p['workRoot']/('admission-'+rid+'.json')
   if admission_path.exists():return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'AUTHORIZATION_REPLAY','REJECTED'),'transport':{'exitCode':None,'reason':'REQUEST_ID_REUSED','stopConfirmed':True}}
   a=read_active(p)
   if op=='investigate_guided' and a is None:raise ValueError('IMPORT_REQUIRED')
   empty=Snapshot('wps-known-synthetic-g02','empty','0'*64,'0'*64,'0'*64,0)
   snapshot=snapshot_of(a) if a else empty
   host=AdmissionLedger(snapshot,protocol='wps.relate.bridge/0.2')
   request=host.issue(rid,op,contract_id=case)
   Draft202012Validator(json.loads((ROOT/'relate-preview/protocol/v0.2/request.schema.json').read_text())).validate(request)
   lease=host.consume(request);key=secrets.token_bytes(32)
   with admission_path.open('xb') as record:record.write(canonical({'requestId':rid,'operation':op,'requestSha256':digest(canonical(request)),'snapshotSha256':snapshot.snapshot_sha256}))
   ticket=sign({'request':request,'snapshot':snapshot.__dict__,'profilePath':str(Path(profile_path).resolve()),'active':a},key)
   try:
    obs=run([sys.executable,'-B',str(ROOT/'relate-preview/bridge/worker.py')],canonical(ticket),
            env=dict(os.environ,WPS_DELEGATION_KEY=key.hex(),PYTHONUTF8='1',DO_NOT_TRACK='1'),cwd=ROOT,
            deadline_seconds=deadline,cancel=cancel)
   except Exception:
    (p['workRoot']/'blocked.json').write_bytes(canonical({'requestId':rid,'reason':'Lifecycle observer failed; termination not independently confirmed'}))
    host.cancel(lease,stop_confirmed=False)
    return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'PROCESS_STOP_UNCONFIRMED','STOP_UNCONFIRMED'),'transport':{'exitCode':None,'reason':'LIFECYCLE_OBSERVER_FAILED','stopConfirmed':False}}
   marker=p['workRoot']/(rid+'.model-active')
   transport={k:v for k,v in obs.items() if k not in ('stdout','stderr')}
   # Preserve raw diagnostic streams privately; never put exception text in UI.
   log=p['workRoot']/('request-'+rid);log.mkdir(exist_ok=False)
   (log/'stdout.txt').write_bytes(obs['stdout']);(log/'stderr.txt').write_bytes(obs['stderr']);(log/'transport.json').write_bytes(canonical(transport))
   if marker.exists() or not obs['stopConfirmed']:
    (p['workRoot']/'blocked.json').write_bytes(canonical({'requestId':rid,'reason':'External model completion or process stop unconfirmed'}))
    host.cancel(lease,stop_confirmed=False)
    return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'PROCESS_STOP_UNCONFIRMED','STOP_UNCONFIRMED'),'transport':transport}
   if obs['reason'] or obs['exitCode']!=0:
    host.cancel(lease,stop_confirmed=True)
    reason=obs['reason'];code=reason if reason in ('USER_CANCELLED','DEADLINE_EXCEEDED') else 'INTERNAL_ERROR'
    return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,code,'CANCELLED' if reason in ('USER_CANCELLED','DEADLINE_EXCEEDED') else 'FAILED'),'transport':transport}
   try:
    result=json.loads(obs['stdout'].decode('utf-8'));response=result['response']
    Draft202012Validator(json.loads((ROOT/'relate-preview/protocol/v0.2/response.schema.json').read_text())).validate(response)
    if canonical(result['request'])!=canonical(request) or response['requestId']!=rid or response['operation']!=op:raise ValueError('WORKER_CORRELATION_FAILED')
    host.check_request_binding(lease,request)
    if op=='import_corpus':
     candidate=result['candidate'];ns=snapshot_of(candidate)
     if sha(Path(candidate['engine'])/'RELATE-LAB-004-G02-ADVERSARIAL/output/evidence-g02-adversarial.rl')!=ns.snapshot_sha256:raise ValueError('CANDIDATE_HASH_CHANGED')
     host.activate_import(lease,ns,final_guards_verified=True)
     temporary=p['workRoot']/('active-'+rid+'.tmp');temporary.write_bytes(canonical(candidate));os.replace(temporary,p['workRoot']/'active.json')
    else:
     r=response['result'];b=request['authorization']['binding']
     if canonical(r['authorization'])!=canonical(request['authorization']) or canonical(r['intent'])!=canonical(request['intent']):raise ValueError('WORKER_SCOPE_CHANGED')
     if r['provenance']['snapshotSha256']!=snapshot.snapshot_sha256 or read_active(p)['snapshot']!=a['snapshot']:raise ValueError('WORKER_SNAPSHOT_CHANGED')
     for action in r['executedActions']:
      if digest(canonical(action['rows']))!=action['rowsSha256']:raise ValueError('WORKER_ROWS_CHANGED')
     if r['rendered']['requestId']!=rid or r['rendered']['contractId']!=case or r['rendered']['snapshotSha256']!=snapshot.snapshot_sha256 or r['rendered']['semanticState']!=r['terminal']['semanticState'] or r['rendered']['origin']!='OllamaSupervised' or r['rendered']['agentSuccess'] is not True:raise ValueError('RENDERER_SCOPE_CHANGED')
     if not host.finish(lease,success=True,final_guards_verified=True):raise ValueError('HOST_PUBLICATION_REFUSED')
    return {'protocol':'wps.relate.windows-host/0.1','response':response,'transport':transport}
   except Exception as failure:
    try:host.finish(lease,success=False,final_guards_verified=False)
    except ValueError:pass
    (log/'response-validation.json').write_bytes(canonical({'status':'FAILED','errorType':type(failure).__name__,'reason':str(failure)[:120]}))
    return {'protocol':'wps.relate.windows-host/0.1','response':error(rid,op,'QUERY_RESULT_INVALID'),'transport':transport}
  finally:
   lock.seek(0);msvcrt.locking(lock.fileno(),msvcrt.LK_UNLCK,1)
 finally:lock.close()

def main():
 parser=argparse.ArgumentParser();parser.add_argument('--profile',required=True);args=parser.parse_args()
 raw=sys.stdin.buffer.read(65537)
 from worker import read_json
 selection={}
 try:
  selection=read_json(raw)
  result=execute(args.profile,selection)
 except Exception as failure:
  known=selection if isinstance(selection,dict) else {}
  invalid=not known or str(failure) in ('UI_SELECTION_FIELDS_INVALID','CANONICAL_SELECTION_REQUIRED','SELECTION_NOT_APPLICABLE','OPERATION_NOT_AVAILABLE')
  result={'protocol':'wps.relate.windows-host/0.1','response':error(known.get('requestId'),known.get('operation'),'INVALID_REQUEST' if invalid else 'INTERNAL_ERROR','REJECTED' if invalid else 'FAILED'),'transport':{'exitCode':None,'reason':'HOST_VALIDATION_FAILED','stopConfirmed':False}}
 print(json.dumps(result,ensure_ascii=False))
if __name__=='__main__':main()
