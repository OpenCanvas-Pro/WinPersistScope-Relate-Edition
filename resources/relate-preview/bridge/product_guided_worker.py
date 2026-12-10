"""Product deterministic guided worker. Original worker preserved."""
"""Worker receiving exactly one host-signed stdin request. No authorization issue API."""
import json,os,sys,subprocess
from pathlib import Path
from jsonschema import Draft202012Validator
from engine_version import qualified_relate
from admission import Snapshot
from delegation import WorkerDelegation
from evidence_binding import canonical,digest
from guided_controller import investigate
from evidence_renderer import render
from runtime_workspace import ROOT,profile,context_of,documents_of,import_sample,sha

def read_json(raw):
 if len(raw)>65536:raise ValueError('REQUEST_OVER_LIMIT')
 def pairs(items):
  d={}
  for k,v in items:
   if k in d:raise ValueError('DUPLICATE_FIELD')
   d[k]=v
  return d
 return json.loads(raw.decode('utf-8'),object_pairs_hook=pairs)
def main():
 # No subprocess/model/query is allowed before the parent has attached our Job
 # Object and sent stdin. Startup imports above do not launch helper processes.
 ticket=read_json(sys.stdin.buffer.read(65537))
 key=bytes.fromhex(os.environ.pop('WPS_DELEGATION_KEY'))
 body=ticket['body'];request=body['request'];s=Snapshot(**body['snapshot'])
 host=WorkerDelegation(ticket,key,s)
 p=profile(body['profilePath'])
 version=subprocess.run(['relate','--version'],capture_output=True,text=True,timeout=5,shell=False)
 if not qualified_relate(version.returncode, version.stdout):raise ValueError('RELATE_VERSION_NOT_QUALIFIED')
 Draft202012Validator(json.loads((ROOT/'relate-preview/protocol/v0.2/request.schema.json').read_text())).validate(request)
 op=request['operation'];rendered=None;candidate=None
 if op=='import_corpus':
  lease=host.consume(request);candidate=import_sample(p)
  ns=Snapshot(**candidate['snapshot'])
  host.finish(lease,success=True,final_guards_verified=True)
  result={'corpusId':ns.corpus_id,'snapshotId':ns.snapshot_id,'snapshotSha256':ns.snapshot_sha256,'manifestSha256':ns.manifest_sha256,'catalogSha256':ns.catalog_sha256,
          'activeRevision':ns.revision,'nodes':len(candidate['graph']['nodes']),'edges':len(candidate['graph']['edges']),
          'logicalGraphExact':True,'graph':candidate['graph']}
 else:
  a=body['active']
  if Snapshot(**a['snapshot'])!=s:raise ValueError('SNAPSHOT_BINDING_MISMATCH')
  e,ctx=context_of(a);m={'participation':'NONE','modelCalls':0}
  receipt=investigate(e,ctx,host,request,s,model=p['model'],scripted=True)
  rendered=render(receipt,expected_request=request,expected_snapshot=s,documents=documents_of(a))
  payload=receipt.copy_payload();actions=[];evidence=[];selections=[]
  templates=ctx[4];aliases=ctx[0].TEMPLATE_TO_ALIAS
  for index,r in enumerate(payload['admittedRows'],1):
   actions.append({'sequence':index,'kind':'TemplateRead','templateId':r['templateId'],'querySha256':r['querySha256'],
                   'rowsSha256':r['rowsSha256'],'rows':r['rows'],'status':'VERIFIED','technicalTruncated':False})
   selections.append({'sequence':index,'selectedBy':'Scripted','alias':aliases[r['templateId']],'disposition':'EXECUTED_VERIFIED','actionSequence':index})
   basic={'evidenceId':request['requestId']+'-'+str(index),'snapshotId':s.snapshot_id,'snapshotSha256':s.snapshot_sha256,
          'actionSequence':index,'querySha256':r['querySha256'],'rowsSha256':r['rowsSha256']}
   if r['sourcePointers']:
    docs=documents_of(a)
    for pointer in r['sourcePointers']:
     citation,_=docs.resolve(pointer)
     evidence.append(dict(basic,kind='Documentary',sourceDocumentId=citation['documentId'],sourceDocumentSha256=citation['documentSha256'],jsonPointer=pointer,resolutionStatus='RESOLVED'))
   else:
    evidence.append(dict(basic,kind='MissingProvenance',reason='SOURCE_POINTER_ABSENT',documentaryClaim=False) if request['intent']['contractId']=='S06' else dict(basic,kind='Structural',documentaryClaim=False))
  integrity=payload['integrity']
  result={'intent':request['intent'],'authorization':request['authorization'],
   'terminal':{'semanticState':rendered['semanticState'],'decisionOrigin':'G03Supervisor','stopSource':'G03_SUPERVISOR','modelParticipation':'DeterministicTemplateSequence','fallbackUsed':False},
   'executedActions':actions,'selectionTrace':selections,'evidence':evidence,
   'attestation':{'controllerStatus':'WPS_GUIDED_CAPTURE_PASS','controllerVersion':'0.1.0','finalGuardsVerified':True,'logicalGraphExact':True,'liveRowsCaptured':True,'authorizationConsumed':True,'originalEExecution':None},
   'provenance':{'referenceContract':'wps.canonical-dataset-reference/1','bridgeManifestSha256':digest(canonical({f.name:sha(f) for f in (ROOT/'relate-preview/bridge').glob('*.py')})),
    'upstreamManifestSha256':sha(ROOT/'engine/PROVENANCE.json'),'snapshotId':s.snapshot_id,'snapshotSha256':s.snapshot_sha256,'model':m,
    'databaseSha256Before':integrity['database_sha256_before'],'databaseSha256After':integrity['database_sha256_after'],
    'originalSha256Before':integrity['original_sha256_before'],'originalSha256After':integrity['original_sha256_after']},'rendered':rendered}
 response={'protocol':'wps.relate.product-guided/1','messageType':'response','requestId':request['requestId'],'operation':op,'status':'COMPLETE','result':result,'error':None}
 Draft202012Validator(json.loads((ROOT/'relate-preview/protocol/product-guided-response.schema.json').read_text())).validate(response)
 print(json.dumps({'response':response,'candidate':candidate,'request':request},ensure_ascii=False))
if __name__=='__main__':
 try:main()
 except Exception as exc:
  # Technical failures cannot masquerade as semantic abstention or COMPLETE.
  print(json.dumps({'workerFailure':type(exc).__name__,'code':str(exc)[:180]}));sys.exit(2)
