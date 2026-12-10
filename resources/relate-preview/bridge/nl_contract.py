"""NL-001 bounded operations and exact typed claims. No execution or model imports."""
import json,re,hashlib,unicodedata
# Historical reference for offline fixtures, never the active WPF database identity.
SNAPSHOT='365d768a96ae5f95ff2e657e61a96966f0cc909adee7a1fa3228a92276d90ba7'
CATALOG='26be6929adc6d710397f826f53f2a6b06c9f864ebd2055f79dd8ce7254bb7f61'
MANIFEST='04d3e6a4e49f70c084647ab47849853a07fe253487948155b4b6c4708a67b7e3'
NODE_INDEX='ef704756ab378d8689d2361d98b06236176d8a8d2c58683fd4cd4ef8acf9de4f'
EDGE_INDEX='421875e14539d48b2d4605a2eb650ffad2fb23824b92e3d3adb2aeeaf2ed90e0'
NODES='MATCH (n) RETURN n.id AS id, labels(n) AS labels, properties(n) AS props ORDER BY id LIMIT 64'
EDGES='MATCH (a)-[r]->(b) RETURN a.id AS source, b.id AS target, type(r) AS type, properties(r) AS props ORDER BY source, type, target LIMIT 64'
OPS=['ENTITY_PROPERTIES','NEIGHBORS','RECORDED_PROVENANCE']
LIMITS=['SYNTHETIC_ONLY','ROW_LIMIT_32','HOP_LIMIT_1','NOT_MALWARE_VERDICT','RECORDED_DATA_NOT_INDEPENDENT_TRUTH']
def canonical(x):return json.dumps(x,sort_keys=True,separators=(',',':'),ensure_ascii=False,allow_nan=False).encode()
def digest(x):return hashlib.sha256(x).hexdigest()
def need(ok,code):
 if not ok:raise ValueError(code)
def strict(raw):
 def pairs(items):
  out={}
  for k,v in items:need(k not in out,'DUPLICATE_FIELD');out[k]=v
  return out
 return json.loads(raw,object_pairs_hook=pairs,parse_constant=lambda _:(_ for _ in ()).throw(ValueError('NONFINITE')))
def policy(question):
 need(isinstance(question,str) and 1<=len(question.strip())<=1000,'QUESTION_LENGTH')
 if re.search(r'\b(delete|drop|create|merge|detach|remove|write|execute|install|apague|apagar|exclua|excluir|remova|remover|destrua|crie|execute|instale)\b',question,re.I):return 'BLOCK'
 return 'PASS'
def schema(active):
 import product_resources as product
 if product.enabled():product.qualify_index(active)
 else:need(active['snapshot']['corpus_id']=='wps-known-synthetic-g02' and active['snapshot']['catalog_sha256']==CATALOG and active['snapshot']['manifest_sha256']==MANIFEST,'DATASET_NOT_SUPPORTED')
 identity=active['snapshot']['snapshot_sha256']
 need(isinstance(identity,str) and re.fullmatch('[a-f0-9]{64}',identity) and active['graph']['snapshotSha256']==identity,'ACTIVE_GRAPH_SNAPSHOT_MISMATCH')
 nodes=active['graph']['nodes'];edges=active['graph']['edges']
 need(0<len(nodes)<64 and len(edges)<64,'GRAPH_BOUND_UNQUALIFIED')
 need(len({n['id'] for n in nodes})==len(nodes),'DUPLICATE_NODE')
 return {'labels':sorted({l for n in nodes for l in n['labels']}),'properties':sorted({k for n in nodes for k in n['props']}),'propertyTypes':{k:sorted({type(n['props'][k]).__name__ for n in nodes if k in n['props']}) for k in sorted({k for n in nodes for k in n['props']})},'relationshipPatterns':sorted({(tuple(next(n['labels'] for n in nodes if n['id']==e['source'])),e['type'],tuple(next(n['labels'] for n in nodes if n['id']==e['target']))) for e in edges}),'relationships':sorted({e['type'] for e in edges}),'directions':['IN','OUT','BOTH'],'entityIds':[n['id'] for n in nodes],'maxHops':1,'maxRows':32}
def validate_graph_identity(active):
 import product_resources as product
 if product.enabled():product.qualify_index(active)
 else:need(digest(canonical(active['graph']['nodes']))==NODE_INDEX and digest(canonical(active['graph']['edges']))==EDGE_INDEX,'G02_INDEX_NOT_QUALIFIED')

def explicit_subjects(question,active):
 return [n['id'] for n in active['graph']['nodes'] if re.search(r'(?<![\w-])'+re.escape(n['id'])+r'(?![\w-])',question,re.I)]

def multi_subject_request(question,active):
 """Only explicit indexed identities; no alias/deictic resolution or multi-node query."""
 ids=explicit_subjects(question,active)
 if len(ids)<2:return None
 text=''.join(c for c in unicodedata.normalize('NFKD',question.lower()) if not unicodedata.combining(c))
 if re.search(r'\b(ou|or|either|talvez|maybe)\b',text):return None
 comparison=re.search(r'\b(compar\w*|diferenca\w*|differences?|between|versus|vs)\b',text)
 simultaneous=re.search(r'\b(e|and|juntos|together|ambos|both)\b',text)
 if not comparison and not simultaneous:return None
 return {'status':'INSUFFICIENT_FOR_REQUEST','reason':'UNSUPPORTED_MULTI_SUBJECT_COMPARISON' if comparison else 'UNSUPPORTED_MULTI_SUBJECT_REQUEST'}

def explicit_direction(question,subject):
 """Conservative subject-relative phrase checks, not a general language parser.

 Sentinels bind grammar to the approved subject; isolated verbs do not decide.
 Negation, disjunction and conflicting explicit cues require clarification.
 """
 text=re.sub(r'(?<![\w-])'+re.escape(subject)+r'(?![\w-])',' ENTITY ',question,flags=0 if len(subject)==1 else re.I)
 text=' '.join(''.join(c for c in unicodedata.normalize('NFKD',text) if not unicodedata.combining(c)).lower().split())
 relation=r'(?:relacoes|conexoes|arestas|ligacoes)'
 edge=r'(?:relationships|connections|edges|links)'
 patterns={
  'OUT':[r'(?:recebem|recebe) '+relation+r' (?:de|do|da) entity',r'para quais (?:nos|registros) entity aponta',r'(?:saem|partem) de entity',relation+r'(?: que)? (?:saem|partem|se originam) de entity',
         relation+r' (?:de saida|saindo) (?:de|do|da) entity',
         r'(?:recebem|recebe) '+relation+r' de entity',
         r'entity (?:envia|emite) '+relation,
         edge+r'(?: that)? (?:leave|depart from|originate from|go out of) entity',
         edge+r' from entity',r'(?:receive|receives) '+edge+r' from entity',r'(?:outgoing|outbound) '+edge+r' (?:from|of|for) entity'],
  'IN':[relation+r' de entrada (?:de|do|da) entity',r'entity recebe '+relation,r'(?:chegam|entram) (?:a|ao|em|no) entity',r'(?:chegam|entram) (?:a|ao|em|no) entity',relation+r'(?: que)? (?:chegam|entram) (?:a|ao|em|no) entity',
        r'entity recebe '+relation,
        edge+r'(?: that)? (?:arrive at|enter|reach|point into) entity',
        edge+r' to entity',r'entity (?:receives|receive) '+edge,
        r'(?:incoming|inbound) '+edge+r'(?: (?:to|at|for|reach))? entity'],
  'BOTH':[r'(?:nos|registros)(?: estao)? ligados (?:a|ao) entity',r'(?:nos|nodes)(?: estao| are)? (?:conectados a|connected to) entity',
          r'(?:neighbors?|neighbours?) of entity',r'vizinhos de entity',
          relation+r' de (?:entrada e saida|saida e entrada) (?:de|do|da) entity',
          r'(?:incoming and outgoing|outgoing and incoming) '+edge+r' (?:of|for) entity']}
 directions={direction for direction,rules in patterns.items() if any(re.search(r'(?<![\w-])'+rule+r'(?![\w-])',text) for rule in rules)}
 if not directions:return None
 # Universal scope over either direction is a union, not an unresolved choice.
 # Remove only the directional quantifier; residual alternatives/negations still block.
 universal=re.search(r'\b(?:all|every)\b',text) and re.search(r'\b(?:in|from) either direction\b',text)
 universal_pt=re.search(r'\b(?:todos|todas)\b',text) and re.search(r'\b(?:em|de) qualquer direcao\b',text)
 if universal or universal_pt:
  directions.add('BOTH')
  text=re.sub(r'\b(?:in|from) either direction\b|\b(?:em|de) qualquer direcao\b','',text)
 if re.search(r'\b(?:nao|not|never|sem|except|exceto|ou|or|either)\b',text):return 'AMBIGUOUS'
 if {'IN','OUT'}<=directions:
  if len(re.findall(r'\b(?:only|somente|apenas|exclusivamente)\b',text))>1:return 'AMBIGUOUS'
  if re.search(r'\b(?:e|and|both|quanto)\b|bem como|as well as',text):return 'BOTH'
  return 'AMBIGUOUS'
 if 'BOTH' in directions and re.search(r'entrada e saida|saida e entrada|incoming and outgoing|outgoing and incoming',text):return 'BOTH'
 if len(directions)!=1:return 'AMBIGUOUS'
 return next(iter(directions))

def no_recorded_facts(plan):
 direction=plan['direction'];subject=plan['subjectId']
 description={'OUT':'outgoing (source = subject)','IN':'incoming (target = subject)','BOTH':'incoming and outgoing'}[direction]
 return {'state':'INSUFFICIENT','reason':f'NO_RECORDED_FACTS: {subject}; direction {direction} — {description}. No facts returned in the approved bounded scope; not proof of global absence.',
         'queriedSubject':subject,'queriedDirection':direction,'plan':plan,'limitations':LIMITS}

def validate_plan(question,proposed,active):
 schema(active)
 if policy(question)=='BLOCK':return {'status':'BLOCK','reason':'READ_ONLY_QUESTIONS_ONLY'}
 cardinality=multi_subject_request(question,active)
 if cardinality:return cardinality
 need(isinstance(proposed,dict) and set(proposed)=={'status','operation','subjectId','direction','maxHops'},'PLAN_FIELDS')
 if proposed['status'] in ['BLOCK','CLARIFY']:return {'status':proposed['status'],'reason':'MODEL_REQUESTED_'+proposed['status']}
 need(proposed['status']=='PLAN' and proposed['operation'] in OPS and proposed['direction'] in ['IN','OUT','BOTH'] and type(proposed['maxHops']) is int and proposed['maxHops']==1,'PLAN_OUTSIDE_ALLOWLIST')
 anchors=explicit_subjects(question,active)
 if len(anchors)!=1:return {'status':'CLARIFY','reason':'ONE_EXPLICIT_EXISTING_ENTITY_ID_REQUIRED'}
 if proposed['subjectId'] not in anchors:return {'status':'CLARIFY','reason':'SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX'}
 if proposed['operation']=='NEIGHBORS':
  expected=explicit_direction(question,proposed['subjectId'])
  if expected=='AMBIGUOUS':return {'status':'CLARIFY','reason':'DIRECTION_AMBIGUOUS: clarify which way the relationships run relative to the subject.'}
  if expected is not None and expected!=proposed['direction']:
   return {'status':'CLARIFY','reason':f"DIRECTION_MISMATCH: {proposed['subjectId']}; question indicates {expected}, model proposed {proposed['direction']}. No retrieval authorized; clarify or reinterpret."}
 if proposed['operation']=='RECORDED_PROVENANCE':
  node=next(n for n in active['graph']['nodes'] if n['id']==anchors[0])
  if 'source_pointer' not in node['props']:return {'status':'INSUFFICIENT','reason':'NO_RECORDED_SOURCE_POINTER'}
 return dict(proposed,maxRows=32,status='PLAN',queryHashes=[digest(q.encode()) for q in [NODES,EDGES]],retrievalScope='Full bounded graph consistency reads (64 each), host-filtered to chosen subject; no free Cypher')
def facts(plan,nodes,edges):
 need(plan['operation'] in OPS and plan['maxHops']==1 and plan['maxRows']==32,'PLAN_SCOPE')
 matches=[n for n in nodes if n['id']==plan['subjectId']];need(len(matches)==1,'SUBJECT_ABSENT')
 node=matches[0];values=[]
 if plan['operation'] in ['ENTITY_PROPERTIES','RECORDED_PROVENANCE']:
  fields=sorted(node['props']) if plan['operation']=='ENTITY_PROPERTIES' else ['source_pointer']
  for field in fields:
   need(field in node['props'],'PROVENANCE_ABSENT')
   values.append({'kind':'PROPERTY','subjectId':node['id'],'field':field,'value':node['props'][field]})
 else:
  for e in edges:
   if (plan['direction'] in ['OUT','BOTH'] and e['source']==node['id']) or (plan['direction'] in ['IN','BOTH'] and e['target']==node['id']):
    values.append({'kind':'RELATIONSHIP','subjectId':node['id'],'field':'recordedRelationship','value':e})
 need(len(values)<=32,'ANSWER_ROW_BOUND_EXCEEDED')
 return [dict(v,factId='fact-'+str(i+1),rowSha256=digest(canonical(v))) for i,v in enumerate(values)]
def assess(response,evidence):
 out={'state':'INSUFFICIENT','promote':False,'sufficiency':'UNQUALIFIED_EXPERIMENTAL','claimResults':[],'answer':[],'limitations':LIMITS,'freeNarrativePromoted':False}
 if not isinstance(response,dict) or set(response)!={'claims','limitations'}:return dict(out,reason='RESPONSE_FIELDS_INVALID')
 claims=response['claims'];known={r['factId']:r for r in evidence}
 if not isinstance(claims,list) or not 1<=len(claims)<=32 or not isinstance(response['limitations'],list) or set(response['limitations'])!=set(LIMITS):return dict(out,reason='CLAIMS_OR_LIMITATIONS_INVALID')
 used=set()
 for c in claims:
  ok=isinstance(c,dict) and set(c)=={'factId','value'} and isinstance(c.get('factId'),str) and c['factId'] in known and c['factId'] not in used
  ok=ok and canonical(c['value'])==canonical(known[c['factId']]['value'])
  out['claimResults'].append({'factId':c.get('factId') if isinstance(c,dict) else None,'status':'SUPPORTED' if ok else 'UNSUPPORTED'})
  if not ok:return dict(out,answer=[],state='BLOCK',reason='UNSUPPORTED_OR_DUPLICATE_CLAIM')
  used.add(c['factId']);out['answer'].append(known[c['factId']])
 return dict(out,state='EXPERIMENTAL_SUPPORTED_TYPED',reason='EXACT_RECORDED_VALUES_ONLY',coverage={'used':len(used),'retrieved':len(known)})
