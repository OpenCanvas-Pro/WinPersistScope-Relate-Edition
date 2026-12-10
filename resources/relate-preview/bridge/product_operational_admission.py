"""Host-owned product authority. Never a human consent or a reusable session token."""
import json, pathlib, time, os
import product_resources as resources

MODE='PRODUCT_GOVERNED_READ_ONLY'
SCHEMA='wps.smith.product-operational-admission/1'
UNLIMITED=dict(cumulativeInvestigationQuota=None,cumulativeLlmCallQuota=None,sessionUsageExpiresAt=None)
def validate_record(record):
 from jsonschema import Draft202012Validator
 schema=json.loads((resources.resources()/'relate-preview/protocol/product-operational-admission.schema.json').read_bytes())
 Draft202012Validator(schema).validate(record)

class ProductAuthority:
 def __init__(self,p):
  resources.need(resources.enabled(),'PRODUCT_CONTEXT_REQUIRED')
  resources.need(os.environ.get('WPS_PRODUCT_OPERATIONAL_MODE')==MODE,'PRODUCT_MODE_NOT_SELECTED')
  self.p=p;self.context=resources.check_context(p);self.used=False
 def check(self):
  resources.need(resources.check_context(self.p)==self.context,'DATASET_GENERATION_RETIRED')
 def admit(self,record,binding,policy,model,model_digest):
  self.check();resources.need(not self.used,'OPERATIONAL_ADMISSION_REPLAY')
  active=record['active'];resources.validate_files(active)
  name,sha=resources.library_identity(active)
  resources.need(resources.digest((resources.resources()/'relate-preview/bridge'/name).read_bytes())==sha,'QUERY_LIBRARY_CHANGED')
  resources.need(0<=time.time()-record['created']<600,'INDIVIDUAL_PLAN_EXPIRED')
  plan=record['plan']
  resources.need(plan['maxHops']==1 and 0<plan['maxRows']<=32,'PRODUCT_PLAN_OUTSIDE_SCOPE')
  self.used=True
  return dict(schema=SCHEMA,mode=MODE,origin='HOST_PRODUCT_POLICY',requestId=record['planId'],planId=record['planId'],questionSha256=record['questionSha256'],validatedPlanSha256=resources.digest(resources.canonical(plan)),semanticBindingSha256=binding,sessionGeneration=self.context['generation'],snapshot=active['snapshot'],model=model,modelDigest=model_digest,semanticPolicy=policy,queryLibrary=dict(path=name,sha256=sha),allowedOperation=plan['operation'],technicalBounds=dict(maxRows=32,maxHops=1,consistencyReadLimit=64,retries=0,individualPlanExpiresEpoch=record['created']+600),createdEpoch=time.time(),**UNLIMITED)

def permission(folder,binding):
 import semantic_intent as semantic
 admission=json.loads((folder/'operational-admission.json').read_bytes());attempt=json.loads((folder/'execution-attempt-v1.json').read_bytes())
 validate_record(admission)
 resources.need(admission['schema']==SCHEMA and admission['mode']==MODE and admission['origin']=='HOST_PRODUCT_POLICY','OPERATIONAL_ADMISSION_INVALID')
 resources.need(attempt['admissionSha256']==resources.digest(resources.canonical(admission)) and admission['semanticBindingSha256']==binding,'OPERATIONAL_ADMISSION_CHANGED')
 record=json.loads((folder/'plan.json').read_bytes())
 resources.need(admission['semanticPolicy']==semantic.identity() and admission['questionSha256']==resources.digest(semantic.text_bytes(record['question'])) and admission['validatedPlanSha256']==resources.digest(resources.canonical(record['plan'])) and admission['snapshot']==record['active']['snapshot'] and admission['allowedOperation']==record['plan']['operation'],'OPERATIONAL_BINDING_CHANGED')
 resources.validate_files(record['active'])
 library=admission['queryLibrary'];resources.need(resources.digest((resources.resources()/'relate-preview/bridge'/library['path']).read_bytes())==library['sha256'],'QUERY_LIBRARY_CHANGED')
 resources.need(all(admission.get(k,'MISSING') is None for k in UNLIMITED),'CUMULATIVE_LIMIT_FORBIDDEN')
 context=json.loads((folder.parent.parent/'context.json').read_bytes())
 resources.need(context['retired'] is False and context['generation']==admission['sessionGeneration'],'DATASET_GENERATION_RETIRED')
 resources.need(context['snapshot']==admission['snapshot'] and context['datasetId']==admission['snapshot']['corpus_id'],'DATASET_CONTEXT_MISMATCH')
 resources.need(not (folder/'cancel').exists(),'USER_CANCELLED')
 expiry=admission['technicalBounds']['individualPlanExpiresEpoch'];resources.need(time.time()<expiry,'INDIVIDUAL_PLAN_EXPIRED')
 return expiry
