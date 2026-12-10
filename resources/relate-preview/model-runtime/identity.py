import hashlib,json,re,sys,urllib.request
from pathlib import Path

MODELS={'M3':'gemma3:12b','M4':'gemma4:e4b-it-q4_K_M'}

EXPECTED={'M3': {'digest': 'b92b218582c521ba287f38f1d6057dcd3c6cbff036f13cac97b5d861f5e58ec3', 'showSha256': '3534c5c12fca719edb7b90a694e876cb4ae9777776fbc01787ef8bea57768cec'}, 'M4': {'digest': 'dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c', 'showSha256': '07c08faef46857b08c15137bc06c7636a20eecc3afee663f639377eeb44f17e0'}}

F111_REVISION='F111-R2-TIMESTAMP-AND-ORDER-ONLY'

EXPECTED_STABLE={'M3': {'stableSha256': '859572c64e1de2ac61f4afd51a1170aa67b00b0bcb69c557e4191d5199dba43d', 'fieldSha256': {'license': 'cc978fe9e7582c110e0d32563ebab3eb32a630b01a4fe7e3dc6c65e2ee09191c', 'modelfile': '53e67acf189ad611bcb09ecaf360ed7d29bf7b05231b0b6fef9b5da3277eedfe', 'parameters': 'debf852cef46f7d73b1ed0e86e14948266c46ae905cd588241cb2d29e59f4212', 'template': 'd41b61e74f6b0cf7f237244ca5750d17f2240ba69935a9e49bdcbeb875c2309b', 'details': '41918941c72913977578b7a59389e63b0ca7e3f18a303701ab93cbbf25b904fc', 'model_info': '66697a15e814134586a500198d15b6ee6be9b298af02f5d43dfc487849c8952c', 'projector_info': '5296216c5bf2c4872422e7b64f0518e2654f9a2775a0f35c8962af2bc4c2acb7', 'capabilities': '6a44be7ffdda9883299815c802eb92019d90558e1c706e2cc145f404838069fa', 'requires': '41b2fccc94b88d3919d60bc6c9fcc830a1daed4afddf98333bc14c11d7ef27c7'}}, 'M4': {'stableSha256': 'c30b924828c8f21aba54bcbf24e31a0ac6911f9ca1d1c25391018d1edb54b0a8', 'fieldSha256': {'thinking': '1e362a375bae1a22b45d732da3a86844d19021a93dd3a197e5d0ef633b5ba48d', 'license': 'dd0560ec90487e341d8bb20b1a3b8c8902248b67e9e5bb99da0b6821a592a85b', 'modelfile': '58c926aa387d6cb26514e6a583c308803e87e77bac7b23879bf712c09fbeb18b', 'parameters': 'c8de183629687b1f7a7c0b75a41ed9bf5ecbf8baf7a20634cd9a38033ccd0d0e', 'template': '39302355407942b6b0b50e1a78741740fc8a31926a4febea429526497e0e6008', 'details': '507785d1035c0362cd25652be5bc031f9f86a652cad3e4bf83e947024f3bb227', 'model_info': '67e4a9004364cffc330d68ce47624621dfbb3be768bb55ed988843bf23ff1dbb', 'projector_info': 'c3a615dee009642a4c3ce9a50c7eebdab457afad9ff7a89c53a4c1f556c8adf6', 'capabilities': '1c4a48c8bba75f5798af100ca82d4a730439b52ebf4bf5fab7240b007b08cdc4', 'requires': '25773959388229f863173491785f0d7e2f599c9387cab017280e0a083f45a6aa'}}}

OPTIONS={'temperature':0,'num_predict':140}

class Failure(Exception):pass

class NoRedirect(urllib.request.HTTPRedirectHandler):
 def redirect_request(self,*args,**kw):return None

CLIENT=urllib.request.build_opener(urllib.request.ProxyHandler({}),NoRedirect())

def canonical(value):return json.dumps(value,sort_keys=True,separators=(',',':'),ensure_ascii=True,allow_nan=False)

def sha(raw):return hashlib.sha256(raw).hexdigest()

def h(obj):return sha(canonical(obj).encode('utf-8'))

def strict(raw):
 def pairs(kvs):
  seen={}
  for k,v in kvs:
   if k in seen:raise ValueError('DUPLICATE_JSON_KEY')
   seen[k]=v
  return seen
 return json.loads(raw,object_pairs_hook=pairs,parse_constant=lambda val:(_ for _ in ()).throw(ValueError('NONFINITE_JSON')))

def load(file):return strict(Path(file).read_text(encoding='utf-8'))

def endpoint(path,data=None,limit=32768,timeout=120):
 if path not in ('/api/version','/api/tags','/api/show','/api/chat'):raise Failure('FORBIDDEN_LOCAL_ENDPOINT')
 req=urllib.request.Request('http://127.0.0.1:11434'+path,data=None if data is None else canonical(data).encode('utf-8'),headers={'Content-Type':'application/json'},method='GET' if data is None else 'POST')
 try:
  with CLIENT.open(req,timeout=timeout) as response:raw=response.read(limit+1)
 except Exception as exc:raise Failure('OLLAMA_UNAVAILABLE_'+type(exc).__name__) from None
 if len(raw)>limit:raise Failure('HTTP_RESPONSE_TOO_LARGE')
 try:return strict(raw.decode('utf-8','strict'))
 except Exception:raise Failure('INVALID_HTTP_RESPONSE_JSON') from None

def digest(tag):
 models=endpoint('/api/tags',limit=2**20).get('models',[])
 matches=[m for m in models if m.get('name')==tag or m.get('model')==tag]
 if len(matches)!=1:raise Failure('MODEL_NOT_FOUND_'+tag)
 result=matches[0]['digest'].removeprefix('sha256:')
 if not re.fullmatch('[0-9a-f]{64}',result):raise Failure('MODEL_DIGEST_INVALID')
 return result

F110_M4_PARAMETERS=('draft_num_predict              3\n'
                  'temperature                    1\n'
                  'top_k                          64\n'
                  'top_p                          0.95')

def show_core(show):
 if not isinstance(show,dict) or 'modified_at' not in show:raise Failure('SHOW_MISSING_REQUIRED_TIMESTAMP')
 return {k:v for k,v in show.items() if k!='modified_at'}

def core_for_identity(key,show):
 core=show_core(show)
 if key=='M4' and isinstance(core.get('parameters'),str):
  current_lines=core['parameters'].split('\n')
  frozen_lines=F110_M4_PARAMETERS.split('\n')
  if len(current_lines)==len(frozen_lines) and sorted(current_lines)==sorted(frozen_lines):
   core['parameters']=F110_M4_PARAMETERS
 return core

def session_identity_view(obj):
 # The original lock preserves all raw observed metadata for audit.
 # Comparisons exclude only volatile /api/show presentation (timestamp and
 # permutation of identical parameter rows). Every observed profile is
 # separately validated against frozen F1.10 digests and stable field hashes.
 if not isinstance(obj,dict) or set(obj.get('models',{}))!=set(MODELS):raise Failure('LOCK_MODEL_MATRIX_INVALID')
 result={k:v for k,v in obj.items() if k!='models'}
 result['models']={}
 for key in MODELS:
  model=obj['models'][key]
  if set(model)!={'tag','digest','showSha256','show','thinking','identityCheck'}:raise Failure('LOCK_MODEL_FIELDS_INVALID_'+key)
  identity=model['identityCheck']
  if set(identity)!={'stableShowSha256','fullShowSha256','referenceFullShowSha256','timestampOnlyDrift','parameterOrderOnlyDrift'}:raise Failure('LOCK_IDENTITY_FIELDS_INVALID_'+key)
  result['models'][key]={'tag':model['tag'],'digest':model['digest'],'thinking':model['thinking'],
   'stableShowSha256':identity['stableShowSha256'],
   'referenceFullShowSha256':identity['referenceFullShowSha256']}
 return result

def verify_model_identity(key, before, after, show):
 # No remediation via re-pull, re-tag, or hash refresh. Pin both digest and model's
 # complete stable /api/show profile to the F1.10 measured candidate.
 expected=EXPECTED[key]['digest']
 if before!=after:raise Failure('MODEL_DIGEST_DRIFT_DURING_FREEZE_'+key)
 if before!=expected:raise Failure('MODEL_DIGEST_MISMATCH_'+key+' expected='+expected+' observed='+before)
 core=core_for_identity(key,show)
 current=h(core)
 stable=EXPECTED_STABLE[key]['stableSha256']
 if current!=stable:
  original=EXPECTED_STABLE[key]['fieldSha256']
  changed=sorted(k for k in set(original)|set(core) if k not in original or k not in core or h(core[k])!=original[k])
  raise Failure('MODEL_SHOW_CORE_MISMATCH_'+key+' changed_fields='+','.join(changed)+' core_sha256='+current)
 return {'stableShowSha256':current,'fullShowSha256':h(show),'referenceFullShowSha256':EXPECTED[key]['showSha256'],
         'timestampOnlyDrift':h(show_core(show))==stable and h(show)!=EXPECTED[key]['showSha256'],
         'parameterOrderOnlyDrift':key=='M4' and show['parameters']!=F110_M4_PARAMETERS}
