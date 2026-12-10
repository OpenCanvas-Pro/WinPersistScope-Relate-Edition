"""Read-only deterministic template retrieval. No model or database calls."""
from pathlib import Path
from nl_contract import canonical,digest,strict,need,NODES,EDGES,explicit_direction,explicit_subjects,schema
LIBRARY_SHA='b09bd08a8e7efd42ed46ef3fa2737465deebdcbbac106fdb75ab0f24b685c640'
def library_identity(active=None):
 import product_resources as product
 if product.enabled() and active is not None:return product.library_identity(active)
 return 'query-library-v0.1.json',LIBRARY_SHA

def library(active=None):
 name,expected=library_identity(active)
 raw=Path(__file__).with_name(name).read_bytes()
 need(digest(raw)==expected,'TEMPLATE_LIBRARY_CHANGED')
 entries=strict(raw)['templates']
 for t in entries:
  need(t['approval']=='HOST_ALLOWLIST' and t['maxRows']==32 and t['maxHops']==1,'TEMPLATE_CONTRACT')
  need([q['cypher'] for q in t['queries']]==[NODES,EDGES],'TEMPLATE_QUERY_ALLOWLIST')
  need(all(digest(q['cypher'].encode())==q['sha256'] for q in t['queries']),'TEMPLATE_b09bd08a8e7efd42ed46ef3fa2737465deebdcbbac106fdb75ab0f24b685c640')
 return entries

def candidates(question,active):
 schema(active);ids=explicit_subjects(question,active)
 direction=explicit_direction(question,ids[0]) if len(ids)==1 else None
 # Stable ranking; every compatible family remains available, no hidden model retry.
 text=question.lower()
 def score(t):
  words={'ENTITY_PROPERTIES':['campos','atributos','propriedades','fields','attributes','properties'],
   'NEIGHBORS':['conex','relaç','ligad','aponta','links','connect','relationships','neighbors'],
   'RECORDED_PROVENANCE':['origem documental','proveniência','ponteiro','provenance','source pointer']}
  return (-sum(w in text for w in words[t['operation']]),0 if direction==t['direction'] else 1,t['templateId'])
 return sorted(library(active),key=score)

def bind(plan,active):
 schema(active);need(plan.get('status')=='PLAN','PLAN_REVALIDATION_FAILED')
 t=next(t for t in library(active) if t['operation']==plan['operation'] and t['direction']==(plan['direction'] if plan['operation']=='NEIGHBORS' else 'BOTH'))
 return dict(plan,templateId=t['templateId'],templateVersion=t['version'],librarySha256=library_identity(active)[1],
  schemaIdentity=t['allowedSchema'],parameters={'subjectId':plan['subjectId']},retrievalBackend=t['backend'])

def summarize(result,plan,question):
 if result.get('state')!='EXPERIMENTAL_SUPPORTED_TYPED':return None
 answer=result['answer'];pt=any(w in question.lower() for w in ['quais','liste','mostre','registros','campos','relações'])
 total=len(answer);coverage=result['coverage'];subject=plan['subjectId']
 if plan['operation']=='NEIGHBORS':
  types={}
  for f in answer:types[f['value']['type']]=types.get(f['value']['type'],0)+1
  direction={'OUT':'de saída','IN':'de entrada','BOTH':'incidentes'}[plan['direction']]
  text=(f'{subject}: {total} relações {direction} sustentadas no escopo recuperado; {len(types)} tipos registrados.' if pt else f'{subject}: {total} supported '+{'OUT':'outgoing','IN':'incoming','BOTH':'incident'}[plan['direction']]+f' relationships in the retrieved scope; {len(types)} recorded types.')
  text+=' '+', '.join(f'{k}: {v}' for k,v in sorted(types.items()))+'.'
 else:
  text=(f'{subject}: {total} valores registrados sustentados no escopo recuperado.' if pt else f'{subject}: {total} supported recorded values in the retrieved scope.')
 text+=(f' Cobertura: {coverage["used"]}/{coverage["retrieved"]} fatos recuperados.' if pt else f' Coverage: {coverage["used"]}/{coverage["retrieved"]} retrieved facts.')
 return {'text':text,'basis':'DETERMINISTIC_FROM_SUPPORTED_FACTS','completeWithinRetrievedScope':coverage['used']==coverage['retrieved'],'recordedFacts':total,'globalCompleteness':False}
