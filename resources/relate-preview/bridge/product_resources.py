"""Checkpoint B resource/identity adapter. No query, model call or authority issuance."""
import hashlib,json,os,pathlib

REGISTRY_SHA='6918402bc52b013a5eeb18085967e10b0d438e8e956e57ad0e083c733b40da7c'
BASE_LIBRARY_SHA='b09bd08a8e7efd42ed46ef3fa2737465deebdcbbac106fdb75ab0f24b685c640'
VARIANT_LIBRARY_SHA='d54ed6a19fe9252ef4f91876292edf6446a84dc009f28e55befb90c3d7889d34'

def need(value,code):
 if not value:raise ValueError(code)

def canonical(value):return json.dumps(value,sort_keys=True,separators=(',',':'),ensure_ascii=False,allow_nan=False).encode()
def digest(raw):return hashlib.sha256(raw).hexdigest()
def enabled():return 'WPS_PRODUCT_RESOURCES' in os.environ
def no_links(path):
 path=pathlib.Path(path).absolute()
 for p in (path,*path.parents):need(not p.is_symlink() and not p.is_junction(),'WORKSPACE_LINK_BLOCKED')
 return path
def inside(path,parent):
 p=no_links(path);need(p.resolve().is_relative_to(no_links(parent).resolve()),'WORKSPACE_PATH_BLOCKED');return p.resolve()
def resources():
 root=no_links(os.environ['WPS_PRODUCT_RESOURCES']).resolve()
 need(root==pathlib.Path(__file__).resolve().parents[2],'RESOURCE_ROOT_MISMATCH');return root
def state():return no_links(os.environ['WPS_PRODUCT_STATE']).resolve()
def check_context(p):
 work=inside(p['workRoot'],state());ctx=json.loads(inside(work/'context.json',work).read_bytes())
 need(ctx['schema']=='wps.dataset-context/1' and ctx['retired'] is False and ctx['generation']==os.environ['WPS_PRODUCT_GENERATION'],'DATASET_GENERATION_RETIRED')
 return ctx
def entry(active):
 raw=(resources()/'contracts/corpus-identities.json').read_bytes()
 need(digest(raw)==REGISTRY_SHA,'EXPERIMENT_REGISTRY_CHANGED')
 matches=[e for e in json.loads(raw)['corpora'] if canonical(e['snapshot'])==canonical(active['snapshot'])]
 need(len(matches)==1,'CORPUS_IDENTITY_NOT_QUALIFIED');return matches[0]
def qualify_index(active):
 e=entry(active);g=active['graph'];need(g['snapshotSha256']==e['snapshot']['snapshot_sha256'],'ACTIVE_GRAPH_SNAPSHOT_MISMATCH')
 need(digest(canonical(g['nodes']))==e['nodesSha256'] and digest(canonical(g['edges']))==e['edgesSha256'],'CORPUS_INDEX_NOT_QUALIFIED')
 need(len(g['nodes'])==e['nodeCount'] and len(g['edges'])==e['edgeCount'] and 0<len(g['nodes'])<64 and len(g['edges'])<64,'GRAPH_BOUND_UNQUALIFIED');return e
def validate_files(active):
 e=qualify_index(active);engine=inside(active['engine'],state());files={}
 for key,relative in e['paths'].items():
  need(not pathlib.Path(relative).is_absolute(),'WORKSPACE_PATH_BLOCKED');path=inside(engine/relative,engine)
  need(digest(path.read_bytes())==e['fileHashes'][key],'CORPUS_ARTIFACT_CHANGED');files[key]=path
 manifest=json.loads(files['manifest'].read_bytes())
 need(manifest['documents']=={'wps-report':e['fileHashes']['report'],'g02-supplement':e['fileHashes']['supplement']},'CORPUS_DOCUMENT_MIX')
 need(digest((resources()/'contracts/CANONICAL-CATALOG.json').read_bytes())==active['snapshot']['catalog_sha256'],'CATALOG_CHANGED')
 return e,files
def library_identity(active):
 qualify_index(active)
 return ('query-library-v0.1.json',BASE_LIBRARY_SHA) if active['snapshot']['corpus_id']=='wps-known-synthetic-g02' else ('query-library-g02-var-01.json',VARIANT_LIBRARY_SHA)

class VariantReader:
 def __init__(self,active):self.active=active
 def verify_files(self):return validate_files(self.active)[0]['snapshot']['snapshot_sha256']
 def run_query(self,q):
  import subprocess
  from nl_contract import NODES,EDGES
  need(q in (NODES,EDGES),'QUERY_NOT_ALLOWED');before=self.verify_files();_,files=validate_files(self.active)
  executable=no_links(os.environ['WPS_RELATE_EXECUTABLE']);need(executable.is_absolute() and executable.is_file(),'RELATE_EXECUTABLE_INVALID')
  need(digest(executable.read_bytes())=='b04051a5c1fa2ee22b15816e05b40557dd6e56cfe268ec3088da94eb9625d071','RELATE_IDENTITY_CHANGED')
  p=subprocess.run([str(executable),'query','--database',str(files['database']),'--mode','envelope','--read-only','--timeout','5s','--max-rows','64',q],capture_output=True,timeout=30,env=dict(os.environ,DO_NOT_TRACK='1'))
  need(p.returncode==0 and len(p.stdout)<=262144,'RELATE_READ_FAILED');value=json.loads(p.stdout)
  need(value.get('truncated') is False and isinstance(value.get('rows'),list) and len(value['rows'])<=64,'RELATE_INVALID_ENVELOPE')
  need(self.verify_files()==before,'FINAL_BYTES_CHANGED');return value['rows']
