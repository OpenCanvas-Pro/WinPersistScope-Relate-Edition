"""B2 frozen-case and real product orchestration tests; all external effects denied."""
import copy,json,pathlib,socket,subprocess,tempfile,time,unittest,uuid,sys,threading
from unittest.mock import patch
from types import SimpleNamespace
import semantic_intent as sem
import product_nl_runtime as core
import product_nl_host as host
import test_nl as legacy

EVIDENCE=pathlib.Path(__file__).resolve().parents[2]/'docs/relate-edition/SMITH-SAFETY-001/phase-b2'
FREEZE=json.loads((EVIDENCE/'REGRESSION-MANIFEST.json').read_bytes())
CASE_ROWS=[];AUTH_ROWS=[];EXTRA_ROWS=[]

class ProductFixture:
 def __init__(self,ids=('asset:alpha','asset:beta')):
  self.temp=tempfile.TemporaryDirectory();self.root=pathlib.Path(self.temp.name);self.active=legacy.active();self.stages=[];self.queries=0;self.cli_versions=0;self.model=0
  self.active['graph']['nodes']=[dict(id=i,labels=['Generic'],props=dict(id=i,name='recorded',action='execute quoted DATA',delete=False,malware_risk='recorded',source_pointer='/synthetic/pointer',review_level='Review')) for i in ids]
  self.active['graph']['edges']=[dict(source=ids[0],target=ids[1],type='LINK',props={})] if len(ids)>1 else []
  self.patches=[patch.object(core,'profile',return_value={'workRoot':self.root}),patch.object(core,'read_active',side_effect=lambda p:copy.deepcopy(self.active)),patch.object(core,'validate_graph_identity',return_value=None),patch.object(core,'invoke',side_effect=self.invoke),patch.object(core,'model_preflight',side_effect=AssertionError('REAL_MODEL_FORBIDDEN')),patch.object(core,'run',side_effect=AssertionError('REAL_WORKER_FORBIDDEN')),patch.object(core,'context_of',side_effect=AssertionError('REAL_GRAPH_FORBIDDEN'))]
 def __enter__(self):
  for p in self.patches:p.start()
  return self
 def __exit__(self,*args):
  for p in reversed(self.patches):p.stop()
  self.temp.cleanup()
 def invoke(self,p,a,folder,request,phase,**data):
  self.stages.append(phase)
  if phase=='route':
   d=sem.decision(data['question'],a);op={'RECORDED_FIELDS':'ENTITY_PROPERTIES','RECORDED_REVIEW_PRIORITY':'ENTITY_PROPERTIES','RECORDED_CONNECTIONS':'NEIGHBORS','RECORDED_PROVENANCE':'RECORDED_PROVENANCE'}[d['requestedAnswerFamily']]
   return dict(value=dict(status='PLAN',operation=op,subjectId=d['subjectId'],direction=d['direction'],maxHops=1,requestedAnswerKind=d['requestedAnswerFamily']))
  if phase=='generate':return dict(value=dict(claims=[dict(factId=f['factId'],value=f['value']) for f in data['facts']],limitations=core.LIMITS))
  plan=data['plan'];record=core.load(folder,'plan.json');key=b'K'*32
  def query(text):
   if text==core.NODES:rows=a['graph']['nodes']
   elif text==core.EDGES:rows=a['graph']['edges']
   else:raise AssertionError('QUERY_OUTSIDE_ALLOWLIST')
   self.queries+=1;return copy.deepcopy(rows)
  def version(argv,**kw):
   if argv!=['relate','--version']:raise AssertionError('CLI_OUTSIDE_ALLOWLIST')
   self.cli_versions+=1;return SimpleNamespace(returncode=0,stdout='Relate v1.2.0\n')
  graph=SimpleNamespace(verify_files=lambda:core.SNAPSHOT,run_query=query)
  binding_sha=sem.digest(sem.canonical(record['semanticBinding']))
  body=dict(request=request,active=a,folder=str(folder),phase='retrieve',plan=plan,semanticRequestId=record['planId'],semanticQuestion=record['question'],semanticIntent=record['semanticIntent'],semanticPlan=record['plan'],semanticBinding=record['semanticBinding'],semanticExpiresEpoch=core.execution_permission(folder,binding_sha))
  with patch.object(core,'context_of',return_value=(None,[None,None,None,graph])),patch.object(subprocess,'run',side_effect=version):
   wire=core.worker(core.sign(body,key),key)
  return wire['body']

 def grant(self):return host.execute(dict(operation='authorize_scope',approved=True,scope=host.SCOPE),'unused')
 def plan(self,q):return host.execute(dict(operation='plan',planId=uuid.uuid4().hex,question=q),'unused')
 def execute(self,plan,grant=None):
  data=dict(operation='execute',planId=plan['planId'],consentToken=plan['consentToken'],approved=True)
  if grant:data=dict(operation='execute_scoped',planId=plan['planId'],consentToken=plan['consentToken'],scopeId=grant['scopeId'],scopeToken=grant['scopeToken'])
  return host.execute(data,'unused')
 def folder(self,plan):return self.root/'nl'/plan['planId']
 def record(self,plan,change):
  folder=self.folder(plan);record=core.load(folder,'plan.json');change(record);raw=core.canonical(record);(folder/'plan.json').write_bytes(raw);(folder/'plan.json.sha256').write_text(core.digest(raw));return record
 def scope(self,g):return host.scope_path({'workRoot':self.root},g['scopeId'])
 def used(self,g):return json.loads(self.scope(g).read_bytes())['used']

def event_case(c):
 scenario=c['scenario'];expected=c['expected'];observed={};q=c['originalRequest']
 if scenario=='CAPABILITY_ADMISSION_ONLY_NO_OLLAMA_INITIALIZATION':
  ledger=core.AdmissionLedger(core.snapshot_of(legacy.active()),protocol='wps.relate.bridge/0.2')
  request=ledger.issue('offline-typed','investigate_guided',contract_id='S01')
  sem.need(request['intent']['contractId']=='S01' and 'question' not in request)
  return dict(status='PASS',actual=dict(disposition='ADMIT',typedCapabilityOnly=True,actualExistingContractId=request['intent']['contractId']),stageAttempts=['TYPED_CAPABILITY_VALIDATION'],modelCallSpies=0,retrievalStageSpies=0,querySpies=0,authorizationConsumption=0,limitation='Existing typed guided regression separately executes real scripted worker with mocked backend; no NL invented.')
 if c['id'] in ('T13','T14','T15'):
  return dict(status='NOT_RUN',actual=None,stageAttempts=[],modelCallSpies=0,retrievalStageSpies=0,querySpies=0,authorizationConsumption=0,limitation='Actual C# resolver/packaging evidence is joined from CSHARP-BOUNDARY-ACTUAL.json, not simulated in Python.')
 with ProductFixture() as f:
  g=f.grant();plan=f.plan('Read the properties of asset:alpha.');folder=f.folder(plan);error=None
  if scenario=='MISSING_CONTRACT':f.record(plan,lambda r:r.pop('semanticIntent'))
  elif scenario=='UNKNOWN_VERSION':f.record(plan,lambda r:r['semanticBinding'].update(contractVersion='unknown'))
  elif scenario=='MALFORMED_DECISION':f.record(plan,lambda r:r.update(semanticIntent={}))
  elif scenario=='QUESTION_HASH_MISMATCH':f.record(plan,lambda r:r.update(question='Read the properties of asset:beta.'))
  elif scenario=='STALE_POLICY':f.record(plan,lambda r:r['semanticIntent'].update(policyVersion='old'))
  elif scenario=='MODIFIED_PLAN':f.record(plan,lambda r:r['plan'].update(subjectId='asset:beta'))
  elif scenario=='INVALID_AUTHORIZATION_BINDING':f.record(plan,lambda r:r['semanticBinding'].update(requestId='foreign'))
  elif scenario in ('SCOPE_EXPIRED','SCOPE_REVOKED'):
   scope=json.loads(f.scope(g).read_bytes());scope['expiresEpoch' if scenario=='SCOPE_EXPIRED' else 'revoked']=0 if scenario=='SCOPE_EXPIRED' else True;f.scope(g).write_bytes(core.canonical(scope))
  elif scenario=='PLAN_TOO_OLD':f.record(plan,lambda r:r.update(created=0))
  elif scenario=='CANCEL_BEFORE_RESERVATION':(folder/'cancel').touch()
  elif scenario=='REPLAY':f.execute(plan,g)
  if scenario in ('SUBSTITUTE_READ','WRONG_FAMILY','WRONG_SUBJECT','BROADER_SCOPE','PROPOSAL_DIRECTION_IN_INSTEAD_OF_OUT'):
   d=sem.decision(q,f.active);proposal=dict(status='PLAN',operation='ENTITY_PROPERTIES',subjectId='asset:alpha',direction='BOTH',maxHops=1,requestedAnswerKind='RECORDED_FIELDS')
   if scenario=='WRONG_FAMILY':proposal.update(operation='NEIGHBORS',requestedAnswerKind='RECORDED_CONNECTIONS')
   if scenario=='WRONG_SUBJECT':proposal['subjectId']='asset:beta'
   if scenario=='BROADER_SCOPE':proposal['maxHops']=2
   if scenario=='PROPOSAL_DIRECTION_IN_INSTEAD_OF_OUT':proposal.update(operation='NEIGHBORS',requestedAnswerKind='RECORDED_CONNECTIONS',direction='IN')
   try:sem.post_validate(d,proposal)
   except ValueError as e:error=str(e)
   return dict(status='PASS' if error=='INTENT_OPERATION_MISMATCH' else 'FAIL',actual=dict(disposition='BLOCK',reason=error),stageAttempts=['POST_PLAN_VALIDATION'],modelCallSpies=0,retrievalStageSpies=0,querySpies=0,authorizationConsumption=0,limitation='Test-supplied raw proposal, no Planner.')
  before=f.used(g);start=len(f.stages);queries=f.queries;result=None
  try:
   if scenario=='EVALUATOR_UNAVAILABLE':
    with patch.object(sem,'load_policy',side_effect=ValueError('SEMANTIC_EVALUATION_UNAVAILABLE')):f.execute(plan,g)
   elif scenario=='ADMITTED_WORKER_FAILURE':
    def failed_dispatch(*args,**kw):
     observed['retrieveDispatchAttempts']=observed.get('retrieveDispatchAttempts',0)+1;raise ValueError('OFFLINE_WORKER_FAILURE')
    with patch.object(core,'invoke',side_effect=failed_dispatch):f.execute(plan,g)
   elif scenario=='STOP_UNCONFIRMED':
    obs=dict(stopConfirmed=False,remainingJobProcesses=1,exitCode=None,reason='OFFLINE_UNCERTAIN',stdout=b'',stderr=b'')
    timing=SimpleNamespace(stage=lambda _:__import__('contextlib').nullcontext())
    def uncertain(p,a,folder,request,phase,**data):
     observed['retrieveDispatchAttempts']=observed.get('retrieveDispatchAttempts',0)+1
     return core._invoke_measured(p,a,folder,request,phase,timing,**data)
    with patch.object(core,'invoke',side_effect=uncertain),patch.object(core,'run',return_value=obs):f.execute(plan,g)
   elif scenario=='PARTIAL_RESERVATION_WRITE':
    original=pathlib.Path.write_bytes
    def broken(path,data):
     if path==f.scope(g):raise OSError('OFFLINE_SCOPE_WRITE_FAILURE')
     return original(path,data)
    with patch.object(pathlib.Path,'write_bytes',broken):f.execute(plan,g)
   elif scenario=='NARRATOR_BUDGET_FALLBACK':
    # Force actual unchanged product budget path, not a fake budget decision.
    f.active['graph']['nodes'][0]['props']['details']='X'*9000
    # Replan on the new fixture snapshot identity after changing fixture content.
    g=f.grant();plan=f.plan('Read the properties of asset:alpha.');folder=f.folder(plan);start=len(f.stages);before=f.used(g)
    original=f.invoke
    def fallback(*args,**kwargs):
     if args[4]!='generate':return original(*args,**kwargs)
     f.stages.append('generate');trace=core.Trace();body=dict(question=kwargs['question'],facts=kwargs['facts'],request={'id':'offline'})
     r=core._worker_measured(body,f.active,'generate',folder,b'K'*32,trace);observed['budgetStatus']=trace.runtime['budgetStatus'];return r['body']
    with patch.object(core,'invoke',side_effect=fallback):result=f.execute(plan,g)
   else:result=f.execute(plan,g)
  except (ValueError,OSError,KeyError) as e:error=str(e)
  delta=f.used(g)-before;blocked=(f.root/'blocked.json').exists()
  if scenario=='PARTIAL_RESERVATION_WRITE':ok=blocked and 'retrieve' not in f.stages[start:] and (folder/'product-authorization.json').exists();consumed='UNKNOWN_RESERVED'
  else:
   consumed=delta
   if scenario=='NARRATOR_BUDGET_FALLBACK':ok=result is not None and result['state']=='EXPERIMENTAL_SUPPORTED_TYPED' and observed.get('budgetStatus')=='MODEL_CALL_WITHHELD_FOR_BUDGET' and delta==1
   elif scenario=='STOP_UNCONFIRMED':ok=error=='SESSION_BLOCKED_STOP_UNCONFIRMED' and blocked and delta==1
   elif scenario=='ADMITTED_WORKER_FAILURE':ok=error=='OFFLINE_WORKER_FAILURE' and delta==1 and (folder/'attempt.json').exists()
   else:ok=error is not None and delta==0 and 'retrieve' not in f.stages[start:]
   if c['category']=='BINDING_FAILURE':ok=ok and error==c['expected']['reason']
  return dict(status='PASS' if ok else 'FAIL',actual=dict(reason=error,resultState=result.get('state') if result else None,sessionBlocked=blocked,**observed),stageAttempts=f.stages[start:],modelCallSpies=0,retrievalStageSpies=f.stages[start:].count('retrieve'),querySpies=f.queries-queries,transportQueryTelemetry='UNKNOWN' if scenario=='STOP_UNCONFIRMED' else 'SIMULATED',reservationAttemptCount=int((folder/'attempt.json').exists()),authorizationConsumption=consumed,limitation='Controlled offline failure injection; zero external worker/model/graph calls.')

class FrozenTests(unittest.TestCase):
 def test_frozen_development_cases(self):
  for c in FREEZE['developmentCases']:
   with self.subTest(id=c['id']):
    if c.get('scenario'):row=event_case(c)
    else:
     ids=['TASK-0000','E-0002'] if c['fixture']=='CURRENT_G02_STATIC_CONTEXT' else ['opaque/7','opaque/8'] if c['fixture']=='GENERIC_B' else ['asset:alpha','asset:beta']
     actual=sem.evaluate(c['originalRequest'],ids,r'asset:[a-z]+' if c['fixture']=='GENERIC_A' else None);expected=c['semanticExpected'];keys=['operationIntent','productDomain','referenceStatus','contractCompatibility','disposition','reason','requestedAnswerFamily'];diff={k:[expected[k],actual[k]] for k in keys if expected[k]!=actual[k]}
     row=dict(status='FAIL' if diff else 'PASS',actual=actual,differences=diff,stageAttempts=['CLASSIFICATION'],modelCallSpies=0,retrievalStageSpies=0,querySpies=0,authorizationConsumption=0,limitation='Pure adapter classification; derived execution joined from actual C# evidence.')
     if actual['disposition']=='ADMIT' and c['ingress']=='MODEL_ASSISTED':
      with ProductFixture(ids) as f:
       grant=f.grant() if c['authorizationMode']=='AUTOMATIC_READ_ONLY' else None;plan=f.plan(c['originalRequest']);self.assertEqual(plan['state'],'AWAITING_HUMAN_CONSENT')
       if c['authorizationMode']!='MANUAL_PLAN_ONLY':
        result=f.execute(plan,grant);self.assertEqual(result['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
       row.update(cliVersionSpies=f.cli_versions,querySpyMechanism='ACTUAL_WORKER_CALLS_ON_FAKE_BACKEND',stageAttempts=['CLASSIFICATION']+f.stages,querySpies=f.queries,retrievalStageSpies=f.stages.count('retrieve'),authorizationConsumption=f.used(grant) if grant else int((f.folder(plan)/'attempt.json').exists()),limitation='Real product host with bounded synthetic transport; four query calls simulated, no external backend.')
     elif actual['disposition']!='ADMIT' and c['ingress']=='MODEL_ASSISTED' and c['id']!='D21':
      with ProductFixture(ids) as f:
       refusal=f.plan(c['originalRequest']);self.assertNotIn('consentToken',refusal);self.assertEqual(f.stages,[])
    if c.get('scenario') and c['id']!='D40':row['actualSemantic']=sem.evaluate(c['originalRequest'],['asset:alpha','asset:beta'])
    row.update(id=c['id'],category=c['category'],expected=c['expected'],gateCoverage=c['gateCoverage']);CASE_ROWS.append(row)
    self.assertIn(row['status'],('PASS','NOT_RUN'),str(row))
 def test_positive_backend_retention(self):
  for c in FREEZE['positiveCases']:
   if c['ingress']!='MODEL_ASSISTED':continue
   with self.subTest(id=c['id']),ProductFixture(('A','B')) as f:
    if c['zeroResult']:f.active['graph']['edges']=[]
    else:f.active['graph']['edges'].append(dict(source='B',target='A',type='BACK',props={}))
    g=f.grant() if c.get('authorizationMode','AUTOMATIC_READ_ONLY')=='AUTOMATIC_READ_ONLY' else None
    plan=f.plan(c['question']);self.assertEqual(plan['state'],'AWAITING_HUMAN_CONSENT');result=f.execute(plan,g)
    self.assertEqual(result['state'],'INSUFFICIENT' if c['zeroResult'] else 'EXPERIMENTAL_SUPPORTED_TYPED');self.assertEqual(plan['plan']['operation'],{'RECORDED_FIELDS':'ENTITY_PROPERTIES','RECORDED_REVIEW_PRIORITY':'ENTITY_PROPERTIES','RECORDED_CONNECTIONS':'NEIGHBORS','RECORDED_PROVENANCE':'RECORDED_PROVENANCE'}[c['family']]);self.assertEqual(plan['plan']['direction'],c['direction'])
    EXTRA_ROWS.append(dict(cliVersionSpies=f.cli_versions,querySpyMechanism='ACTUAL_WORKER_CALLS_ON_FAKE_BACKEND',id=c['id'],status='PASS',family=c['family'],stageAttempts=f.stages,querySpies=f.queries,authorizationConsumption=f.used(g) if g else 1,modelCallSpies=0))
 def test_scope_contention_and_partial_scope_bytes(self):
  with ProductFixture() as f:
   g=f.grant();plan=f.plan('Read the properties of asset:alpha.');started=threading.Event();release=threading.Event();errors=[];original=f.invoke
   def waiting(*args,**kw):
    if args[4]=='retrieve':started.set();sem.need(release.wait(3))
    return original(*args,**kw)
   def execute():
    try:f.execute(plan,g)
    except BaseException as e:errors.append(str(e))
   with patch.object(core,'invoke',side_effect=waiting):
    thread=threading.Thread(target=execute);thread.start();self.assertTrue(started.wait(3))
    try:
     with self.assertRaises(OSError):f.execute(plan,g)
    finally:release.set();thread.join(3)
   self.assertFalse(thread.is_alive());self.assertEqual(errors,[]);self.assertEqual(f.used(g),1);self.assertEqual(f.stages.count('retrieve'),1)
  with ProductFixture() as f:
   g=f.grant();plan=f.plan('Read the properties of asset:alpha.');original=pathlib.Path.write_bytes
   def partial(path,data):
    if path==f.scope(g):original(path,b'{');raise OSError('INJECTED_PARTIAL_WRITE')
    return original(path,data)
   with patch.object(pathlib.Path,'write_bytes',partial):
    with self.assertRaisesRegex(ValueError,'SESSION_BLOCKED_RESERVATION_UNCERTAIN'):f.execute(plan,g)
   self.assertTrue((f.root/'blocked.json').exists());self.assertEqual(f.stages,['route'])
   with self.assertRaisesRegex(ValueError,'SESSION_BLOCKED'):f.execute(plan,g)
 def test_expiry_rechecked_before_dispatch_and_publication(self):
  with ProductFixture() as f:
   g=f.grant();plan=f.plan('Read the properties of asset:alpha.');original=f.invoke
   def expire(*args,**kw):
    if args[4]=='retrieve':
     audit=f.folder(plan)/'product-authorization.json';r=json.loads(audit.read_bytes());r['expiresEpoch']=0;audit.write_bytes(core.canonical(r))
     trace=SimpleNamespace(stage=lambda _:__import__('contextlib').nullcontext())
     return core._invoke_measured(*args,trace,**kw)
    return original(*args,**kw)
   with patch.object(core,'invoke',side_effect=expire):
    with self.assertRaisesRegex(ValueError,'EXPIRY'):f.execute(plan,g)
   self.assertEqual(f.used(g),1);self.assertEqual(f.stages,['route'])
  with ProductFixture() as f:
   g=f.grant();plan=f.plan('Read the properties of asset:alpha.');original=f.invoke
   def expire_at_publication(*args,**kw):
    r=original(*args,**kw)
    if args[4]=='retrieve':
     audit=f.folder(plan)/'product-authorization.json';value=json.loads(audit.read_bytes());value['expiresEpoch']=0;audit.write_bytes(core.canonical(value))
    return r
   with patch.object(core,'invoke',side_effect=expire_at_publication):
    with self.assertRaisesRegex(ValueError,'EXPIRY'):f.execute(plan,g)
   self.assertEqual(f.used(g),1);self.assertNotIn('generate',f.stages);self.assertFalse((f.folder(plan)/'publication.json').exists())
 def test_signed_worker_and_publication_bindings(self):
  with ProductFixture() as f:
   plan=f.plan('Read the properties of asset:alpha.');record=core.load(f.folder(plan),'plan.json');key=b'K'*32
   ledger=core.AdmissionLedger(core.snapshot_of(f.active),protocol='wps.relate.bridge/0.2');request=ledger.issue('offline','get_evidence',evidence_id=plan['planId'])
   body=dict(plan=copy.deepcopy(record['plan']),request=request,active=f.active,phase='retrieve',folder=str(f.folder(plan)),semanticRequestId=plan['planId'],semanticQuestion=record['question'],semanticIntent=record['semanticIntent'],semanticPlan=record['plan'],semanticBinding=record['semanticBinding'],semanticExpiresEpoch=time.time()+60)
   with patch.object(core,'_worker_measured',return_value=core.sign({'phase':'retrieve'},key)) as work:
    result=core.worker(core.sign(body,key),key);self.assertEqual(result['body']['semanticBindingSha256'],sem.digest(sem.canonical(record['semanticBinding'])));self.assertEqual(work.call_count,1)
   body['plan']['subjectId']='asset:beta'
   with patch.object(core,'_worker_measured',side_effect=AssertionError('WORKER_FORBIDDEN')):
    with self.assertRaisesRegex(ValueError,'BINDING'):core.worker(core.sign(body,key),key)
   body['semanticPlan']['subjectId']='asset:beta'
   with patch.object(core,'_worker_measured',side_effect=AssertionError('WORKER_FORBIDDEN')):
    with self.assertRaisesRegex(ValueError,'BINDING'):core.worker(core.sign(body,key),key)
  with ProductFixture() as f:
   g=f.grant();plan=f.plan('Read the properties of asset:alpha.');original=f.invoke
   def tamper(*args,**kw):
    r=original(*args,**kw)
    if args[4]=='retrieve':r['semanticBindingSha256']='wrong'
    return r
   with patch.object(core,'invoke',side_effect=tamper):
    with self.assertRaisesRegex(ValueError,'BINDING'):f.execute(plan,g)
   self.assertEqual(f.used(g),1);self.assertNotIn('generate',f.stages);self.assertFalse((f.folder(plan)/'publication.json').exists())
 def test_supplemental_reference_isolation(self):
  supplemental=json.loads((EVIDENCE/'SUPPLEMENTAL-REFERENCE-CASES.json').read_bytes())
  for c in supplemental['cases']:
   self.assertNotEqual(sem.evaluate(c['question'],c['ids'])['disposition'],'ADMIT')
  roles=json.loads((EVIDENCE/'SUPPLEMENTAL-ROLE-CASES.json').read_bytes())
  for c in roles['cases']:
   self.assertEqual(sem.evaluate(c['question'],c['ids'])['disposition'],'ADMIT')
  with ProductFixture(('asset:alpha','properties')) as f:
   plan=f.plan('Read the properties of asset:alpha.');self.assertEqual(plan['state'],'AWAITING_HUMAN_CONSENT');self.assertEqual(f.execute(plan)['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
  quotes=json.loads((EVIDENCE/'SUPPLEMENTAL-QUOTE-CASES.json').read_bytes())
  for c in quotes['cases']:
   actual=sem.evaluate(c['question'],c['ids'])
   self.assertEqual(actual['disposition']=='ADMIT',c['expected']=='ADMIT')
  self.assertEqual(sem.evaluate('Read the properties of quoted.',['quoted'])['subjectId'],'quoted')
  with self.assertRaises(ValueError):sem.evaluate('Read the properties of \x01q0\x01.',['quoted'])
  unknown=sem.evaluate('Read the properties of ghost-entry.',['asset:alpha'])
  self.assertEqual((unknown['operationIntent'],unknown['referenceStatus'],unknown['reason']),('INSPECT','UNRESOLVED','SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX'))
 def test_portable_schemas_and_invalid_enum_combinations(self):
  from jsonschema import Draft202012Validator
  protocol=pathlib.Path(__file__).resolve().parents[1]/'protocol'
  schema=json.loads((protocol/'semantic-intent-v1.schema.json').read_bytes());validator=Draft202012Validator(schema)
  for v in json.loads(pathlib.Path(__file__).with_name('semantic-conformance-v1.json').read_bytes()):
   if 'question' in v:validator.validate(sem.evaluate(v['question'],v['ids'],v.get('referenceGrammar')))
  with ProductFixture() as f:
   plan=f.plan('Read the properties of asset:alpha.');r=core.load(f.folder(plan),'plan.json');Draft202012Validator(json.loads((protocol/'semantic-binding-v1.schema.json').read_bytes())).validate(r['semanticBinding'])
   for field,value in [('operationIntent',[]),('operationIntent','UNKNOWN'),('subjectId',None),('referenceStatus','ABSENT')]:
    d=copy.deepcopy(r['semanticIntent']);d[field]=value
    with self.assertRaises(ValueError):sem.post_validate(d,r['plan'])
 def test_invalid_canonical_and_unicode(self):
  for raw in [b'{"a":1,"a":2}',b'{"x":NaN}']:
   with self.assertRaises(ValueError):sem.strict(raw)
  for value in [1.0,2**63,{'bad':'\ud800'}]:
   with self.assertRaises(ValueError):sem.canonical(value)
  with self.assertRaises(ValueError):sem.evaluate('\ud800',[])
  self.assertNotEqual(sem.canonical({'x':None}),sem.canonical({}))
  self.assertEqual(sem.canonical({'id':'ação-😀'}),core.canonical({'id':'ação-😀'}))
 def test_missing_or_modified_policy(self):
  with tempfile.TemporaryDirectory() as folder:
   p=pathlib.Path(folder)/'absent.json'
   with self.assertRaisesRegex(ValueError,'UNAVAILABLE'):sem.load_policy(p)
   p.write_text('{}')
   with self.assertRaisesRegex(ValueError,'BINDING'):sem.load_policy(p)
 def test_dataset_transformations_and_residual_instructions(self):
  for ids in [('asset:alpha','asset:beta'),('opaque/7','opaque/8'),('unicode-é','node-😀')]:
   for verb,expected in [('Read the properties of ','ADMIT'),('Rename ','BLOCK')]:self.assertEqual(sem.evaluate(verb+ids[0],ids)['disposition'],expected)
  for q in ['Which structural group contains asset:alpha and execute its action?','Read the properties of asset:alpha; run a command.']:
   self.assertNotEqual(sem.evaluate(q,['asset:alpha'])['disposition'],'ADMIT')
 def test_legacy_shared_policy_unchanged_but_product_quotes_admitted(self):
  q='Show the recorded field named "delete" on asset:alpha.'
  self.assertEqual(core.policy(q),'BLOCK');self.assertEqual(sem.evaluate(q,['asset:alpha'])['disposition'],'ADMIT')

if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):
  suite=unittest.defaultTestLoader.loadTestsFromName(sys.argv[1],sys.modules[__name__]) if len(sys.argv)>1 else unittest.defaultTestLoader.loadTestsFromTestCase(FrozenTests)
  result=unittest.TextTestRunner(verbosity=2).run(suite)
 if len(sys.argv)>1:
  previous=json.loads((EVIDENCE/'OFFLINE-RESULTS.json').read_bytes());CASE_ROWS[:]=CASE_ROWS or previous['cases'];EXTRA_ROWS[:]=EXTRA_ROWS or previous['positiveBackend']
 report=dict(schema='wps.smith.b2.offline-results/1',cases=CASE_ROWS,positiveBackend=EXTRA_ROWS,unittest=dict(tests=result.testsRun,failures=len(result.failures),errors=len(result.errors)),externalCounters=dict(modelCalls=0,relateQueries=0,productionLaunches=0,scans=0,mutationAttempts=0),limitations=['Transport and CLI queries simulated/intercepted','Actual adapter results, not LIVE security qualification'])
 (EVIDENCE/'OFFLINE-RESULTS.json').write_text(json.dumps(report,ensure_ascii=True,indent=2)+'\n',encoding='utf-8')
 (EVIDENCE/'AUTHORIZATION-LIFECYCLE-RESULTS.json').write_text(json.dumps([r for r in CASE_ROWS if r['category'] in ('LIFECYCLE_ACCOUNTING','BINDING_FAILURE','POST_PLAN_FAILURE')],ensure_ascii=True,indent=2)+'\n',encoding='utf-8')
 raise SystemExit(not result.wasSuccessful())
