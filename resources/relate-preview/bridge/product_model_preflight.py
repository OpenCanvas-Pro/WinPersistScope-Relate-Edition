"""Runtime-only adapter: exact extracted frozen identity/fallback functions, no laboratory bank."""
import hashlib,importlib.util,json,pathlib,sys
MODEL='gemma4:e4b-it-q4_K_M'
MODEL_SHA='dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c'
GEN_OPTIONS={'temperature':0,'num_predict':1000}
ROOT=pathlib.Path(__file__).resolve().parents[1]/'model-runtime'
PROVENANCE_SHA='a78ecd42f54ef3882ba9f66105bd6ecec463e7d3a62de9f6c6c91a0dbf2f985c'
def verify_closure():
 raw=(ROOT/'PROVENANCE.json').read_bytes()
 if hashlib.sha256(raw).hexdigest()!=PROVENANCE_SHA:raise ValueError('MODEL_RUNTIME_PROVENANCE_CHANGED')
 from product_resources import no_links
 no_links(ROOT)
 for entry in json.loads(raw)['files']:
  if entry['path'] not in ('identity.py','fallback.py','model-lock.json','gate.py','portability.py'):raise ValueError('MODEL_RUNTIME_FILE_UNKNOWN')
  path=no_links(ROOT/entry['path'])
  if hashlib.sha256(path.read_bytes()).hexdigest()!=entry['sha256']:raise ValueError('MODEL_RUNTIME_BYTES_CHANGED')
def module(name):
 verify_closure();key='wps_product_model_'+name
 if key not in sys.modules:
  spec=importlib.util.spec_from_file_location(key,ROOT/(name+'.py'));value=importlib.util.module_from_spec(spec);spec.loader.exec_module(value);sys.modules[key]=value
 return sys.modules[key]
def model_preflight():
 verify_closure();lib=module('identity');fallback=module('fallback')
 bound,lock,att=module('portability').locked_runtime(lib,fallback,ROOT/'model-lock.json')
 if lib.OPTIONS!={'temperature':0,'num_predict':140} or lib.F111_REVISION!='F111-R2-TIMESTAMP-AND-ORDER-ONLY':raise ValueError('FROZEN_OPTIONS_CHANGED')
 return bound,lock,att
def gate():return module('gate')
if __name__=='__main__':
 try:
  _,_,att=model_preflight();print(json.dumps(dict(state='MODEL_PREFLIGHT_READY',model=MODEL,digest=MODEL_SHA,attestation=att,noInference=True)))
 except Exception as error:
  print(json.dumps(dict(state='MODEL_PREFLIGHT_BLOCKED',reason=str(error)[:240],errorType=type(error).__name__)));sys.exit(2)
