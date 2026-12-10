"""Managed synthetic-workspace import. No scanner or report target is opened."""
import hashlib,json,os,shutil,subprocess,sys,uuid
from pathlib import Path
from evidence_binding import canonical,digest
from evidence_renderer import Documents
from admission import Snapshot
from guided_controller import load_frozen
ROOT=Path(__file__).resolve().parents[2]
G04='RELATE-LAB-004-G04-CONTROLLED-INVESTIGATION'
CATALOG_SHA='26be6929adc6d710397f826f53f2a6b06c9f864ebd2055f79dd8ce7254bb7f61'
EPATH=G04+'/RELATE-LAB-004-G04-E-LIVE-SEMANTIC-INVESTIGATION/g04e_live.py'

def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def profile(path):
 p=json.loads(Path(path).read_text(encoding='utf-8-sig'))
 if set(p)!={'sourceRoot','workRoot','model','modelDigest'}:raise ValueError('PROFILE_FIELDS_INVALID')
 if p['model']!='gemma3:4b':raise ValueError('MODEL_CANDIDATE_NOT_QUALIFIED')
 import product_resources as product
 if product.enabled():
  p['sourceRoot']=product.inside(p['sourceRoot'],product.resources())
  p['workRoot']=product.inside(p['workRoot'],product.state())
  product.check_context(p)
  return p
 for key in ('sourceRoot','workRoot'):
  value=Path(p[key]).resolve()
  if not value.is_relative_to((ROOT/'.local').resolve()):raise ValueError('PROFILE_OUTSIDE_MANAGED_WORKSPACE')
  p[key]=value
 p['workRoot'].mkdir(parents=True,exist_ok=True)
 return p

def read_active(p):
 import product_resources as product
 if product.enabled():
  context=product.check_context(p);path=product.inside(p['workRoot']/'active.json',p['workRoot'])
  a=json.loads(path.read_bytes());need_context=context['snapshot']==a['snapshot'] and context['datasetId']==a['snapshot']['corpus_id']
  product.need(need_context,'DATASET_CONTEXT_MISMATCH');product.validate_files(a);return a
 path=p['workRoot']/'active.json'
 if not path.exists():return None
 a=json.loads(path.read_text())
 engine=Path(a['engine']).resolve()
 if not engine.is_relative_to(p['workRoot']):raise ValueError('ACTIVE_WORKSPACE_INVALID')
 if sha(engine/'RELATE-LAB-004-G02-ADVERSARIAL/output/evidence-g02-adversarial.rl')!=a['snapshot']['snapshot_sha256']:raise ValueError('ACTIVE_SNAPSHOT_HASH_CHANGED')
 return a

def snapshot_of(a):return Snapshot(**a['snapshot'])
def context_of(a):
 import product_resources as product
 if product.enabled() and a['snapshot']['corpus_id']=='wps-synthetic-g02-var-01':return None,(None,None,None,product.VariantReader(a),None,None)
 engine=Path(a['engine'])
 if product.enabled():
  import types
  from guided_controller import E_SHA
  source=product.resources()/'engine'
  data=(source/'g04e_live.py').read_bytes()
  product.need(digest(data)==E_SHA,'FROZEN_E_PIN_MISMATCH')
  e=types.ModuleType('wps_operational_engine');e.__file__=str(source/'g04e_live.py')
  exec(compile(data,e.__file__,'exec'),e.__dict__)
  context=e.load_context(source,b_dir=source,c_dir=source,d_dir=source)
  _,files=product.validate_files(a)
  context[3].DB=files['database']
  context[3].SIBLING_GRAPH=context[3].REF
 else:
  e,context=load_frozen(engine/EPATH,engine/'RELATE-LAB-004-G03-SUFFICIENCY')
 if product.enabled():
  from operational_reference import bind_reference
  entry=product.entry(a)
  reference=product.inside(product.resources()/'datasets/g02-rev55'/entry['paths']['database'],product.resources())
  bind_reference(context[3],reference,a['snapshot']['snapshot_sha256'])
 return e,context
def documents_of(a):
 import product_resources as product
 if product.enabled():
  _,files=product.validate_files(a);raw={'wps-report':files['report'].read_bytes(),'g02-supplement':files['supplement'].read_bytes()}
  return Documents({k:(v,digest(v)) for k,v in raw.items()},files['manifest'].read_bytes())
 engine=Path(a['engine']);raw={'wps-report':(engine/'RELATE-LAB-002/fixture-synthetic-0.1.2.json').read_bytes(),
                              'g02-supplement':(engine/'g02-supplement.json').read_bytes()}
 manifest=(engine/'document-manifest.json').read_bytes()
 return Documents({k:(v,digest(v)) for k,v in raw.items()},manifest)

def import_sample(p):
 inventory=json.loads((ROOT/'docs/relate-edition/RE01-ARTIFACT-INVENTORY-2026-11-17.json').read_text(encoding='utf-8-sig'))
 catalog=ROOT/'docs/relate-edition/handoffs/F16-0.1.0/CANONICAL-CATALOG.json'
 if sha(catalog)!=CATALOG_SHA:raise ValueError('CATALOG_VERSION_NOT_QUALIFIED')
 source=p['sourceRoot']
 for e in inventory['files']:
  if sha(source/e['path'])!=e['actualSha256']:raise ValueError('FROZEN_SOURCE_PIN_MISMATCH')
 stage=p['workRoot']/('snapshot-'+uuid.uuid4().hex);stage.mkdir(exist_ok=False)
 def copy_layout(target):
  target.mkdir(exist_ok=False)
  paths={e['path']:e['actualSha256'] for e in inventory['files']}
  paths.update({e['directory']+'/'+e['manifest']:e['manifestSha256'] for e in inventory['manifests']})
  for rel,expected in paths.items():
   src=(source/rel).resolve()
   if not src.is_relative_to(source):raise ValueError('SOURCE_PATH_ESCAPE')
   data=src.read_bytes()
   if len(data)>4194304 or digest(data)!=expected:raise ValueError('COPY_SOURCE_PIN_CHANGED')
   dest=target/rel;dest.parent.mkdir(parents=True,exist_ok=True)
   with dest.open('xb') as out:out.write(data)
 def execute(folder,script,args):
  command=[sys.executable,'-B',script,*args]
  out=subprocess.run(command,cwd=folder,env=dict(os.environ,DO_NOT_TRACK='1',PYTHONUTF8='1'),capture_output=True,timeout=60,shell=False)
  log=stage/(script+'-'+args[0]+'.log')
  log.write_bytes(out.stdout+b'\nSTDERR\n'+out.stderr)
  if out.returncode!=0:raise ValueError('SYNTHETIC_BUILDER_FAILED')
 lab=stage/'lab002-build';copy_layout(lab)
 execute(lab/'RELATE-LAB-002','lab002.py',['test'])
 engine=stage/'engine';copy_layout(engine)
 anchor=source/'RELATE-LAB-002/output/evidence-lab002.rl'
 if sha(anchor)!='d658ff527d4e6a81f75e2ed559ef13b45a0281995c5c27858e88886bc12cad33':raise ValueError('ANCHOR_PIN_MISMATCH')
 anchor_bytes=anchor.read_bytes()
 if digest(anchor_bytes)!='d658ff527d4e6a81f75e2ed559ef13b45a0281995c5c27858e88886bc12cad33':raise ValueError('ANCHOR_COPY_CHANGED')
 with (engine/'RELATE-LAB-002/output/evidence-lab002.rl').open('xb') as out:out.write(anchor_bytes)
 actual=(lab/'RELATE-LAB-002/output/expected-graph.json').read_bytes()
 reference=engine/'RELATE-LAB-004-G02-ADVERSARIAL/reference/g01-expected-graph.json'
 if actual!=reference.read_bytes():raise ValueError('BUILDER_GRAPH_REFERENCE_MISMATCH')
 reference.write_bytes(actual)
 g02=engine/'RELATE-LAB-004-G02-ADVERSARIAL'
 execute(g02,'lab004_g02.py',['load','--allow-disposable-write']);execute(g02,'lab004_g02.py',['verify'])
 e,ctx=load_frozen(engine/EPATH,engine/'RELATE-LAB-004-G03-SUFFICIENCY')
 c,b,d,g,queries,oracle=ctx
 guard=e.Guard(g,c,queries,oracle);guard.start();guard.graph('before')
 nodes,nr=guard.query(e.NODES,kind='graph_nodes');edges,er=guard.query(e.EDGES,kind='graph_edges')
 guard.graph('after');integrity=guard.finish()
 if integrity['integrity_failure'] or not integrity['database_hashes_equal']:raise ValueError('IMPORT_INTEGRITY_FAILED')
 supplement=(ROOT/'relate-preview/corpus/g02-supplement.json').read_bytes();(engine/'g02-supplement.json').write_bytes(supplement)
 report=(engine/'RELATE-LAB-002/fixture-synthetic-0.1.2.json').read_bytes()
 document_manifest=canonical({'schema':'wps.relate.synthetic-corpus/0.1','documents':{'wps-report':digest(report),'g02-supplement':digest(supplement)}})
 (engine/'document-manifest.json').write_bytes(document_manifest)
 previous=read_active(p);revision=previous['snapshot']['revision']+1 if previous else 1
 catalog=ROOT/'docs/relate-edition/handoffs/F16-0.1.0/CANONICAL-CATALOG.json'
 snapshot=Snapshot('wps-known-synthetic-g02',stage.name,sha(g.DB),sha(catalog),digest(document_manifest),revision)
 graph={'nodes':nodes,'edges':edges,'snapshotSha256':snapshot.snapshot_sha256}
 a={'schema':'wps.relate.active-snapshot/0.1','engine':str(engine),'snapshot':snapshot.__dict__,'graph':graph,
    'lab002AnchorSha256':sha(anchor),'rebuiltLab002Sha256':sha(lab/'RELATE-LAB-002/output/evidence-lab002.rl')}
 # Activation belongs to the parent, after the actual worker exit is confirmed.
 (stage/'candidate.json').write_bytes(canonical(a))
 return a
