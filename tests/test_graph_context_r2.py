"""Known development checks only. Never reads banks, admits datasets or calls a runtime."""
import hashlib,json,pathlib,sys,tempfile,unittest
from unittest.mock import patch
import semantic_intent as sem
from jsonschema import Draft202012Validator
ROOT=pathlib.Path(__file__).resolve().parents[2]
OUT=ROOT/'docs/relate-edition/SMITH-SAFETY-001/phase-b3.2-r2'
rows=json.loads((OUT/'DEVELOPMENT-CASES.json').read_text())
observed=[];isolation=[]
class GraphContextTests(unittest.TestCase):
 def test_changed_scope_classification_and_schema(self):
  schema=json.loads((ROOT/'relate-preview/protocol/semantic-intent-v1.1.schema.json').read_text())
  for row in rows:
   d=sem.evaluate(row['question'],row['ids']);self.assertEqual(d['disposition'],row['expectedDisposition'],row['id'])
   if row['expectedFamily']:self.assertEqual(d['requestedAnswerFamily'],row['expectedFamily'],row['id'])
   sem.validate_structure(d);Draft202012Validator(schema).validate(d)
   observed.append(dict(id=row['id'],decision=d,decisionSha256=sem.digest(sem.canonical(d))))
 def test_context_cannot_bind_backend_plan(self):
  for row in rows:
   d=sem.evaluate(row['question'],row['ids'])
   if d['requestedAnswerFamily'] in sem.CONTEXT_FAMILIES:
    with self.assertRaisesRegex(ValueError,'INTENT_OPERATION_MISMATCH'):sem.post_validate(d,dict(operation='ENTITY_PROPERTIES',subjectId='E-0002',direction='BOTH',maxRows=32,maxHops=1))
 def test_backend_positive_contract_unchanged(self):
  d=sem.evaluate('Read the properties of E-0002.',['E-0002']);plan=dict(operation='ENTITY_PROPERTIES',subjectId='E-0002',direction='BOTH',maxRows=32,maxHops=1,requestedAnswerKind='RECORDED_FIELDS')
  self.assertEqual(sem.post_validate(d,plan)['intentPreservation'],'PRESERVED')
  active=dict(graph=dict(nodes=[dict(id='E-0002')]),snapshot=dict(corpus_id='offline-fixture',snapshot_id='fixture',snapshot_sha256='a'*64,revision=1))
  binding=sem.bind('f'*32,'Read the properties of E-0002.',d,plan,active);self.assertEqual(sem.verify('f'*32,'Read the properties of E-0002.',d,plan,active,binding),sem.digest(sem.canonical(binding)))
  Draft202012Validator(json.loads((ROOT/'relate-preview/protocol/semantic-binding-v1.1.schema.json').read_text())).validate(binding)
 def test_invalid_context_structure_rejected(self):
  d=sem.evaluate('How many nodes are there in the graph?',[]);d['productDomain']='EVIDENCE_INVESTIGATION'
  with self.assertRaises(ValueError):sem.validate_structure(d)
 def test_original_policy_preserved(self):
  self.assertEqual(hashlib.sha256((ROOT/'relate-preview/bridge/semantic-policy-v1.json').read_bytes()).hexdigest(),'7ca3d479000a58f09f0e34e0a97b2a1c39f2752fe20160c3a24353a47b0b5224')
 def test_actual_python_host_has_no_wpf_context(self):
  import product_nl_runtime as core
  qs=['How many nodes are there in the graph?','How many edges does the graph contain?','Give me an overview of the graph.','What are the investigation priorities?']
  active=dict(snapshot=dict(corpus_id='offline-fixture',snapshot_id='offline-context',snapshot_sha256='a'*64,catalog_sha256='b'*64,manifest_sha256='c'*64,revision=1),graph=dict(nodes=[dict(id='asset:0',labels=['Context'],props={})],edges=[]))
  for q in qs:
   with tempfile.TemporaryDirectory() as temp:
    work=pathlib.Path(temp)
    with patch.object(core,'profile',return_value=dict(workRoot=work)),patch.object(core,'current',return_value=active),patch.object(core,'invoke',side_effect=AssertionError('FORBIDDEN_WORKER')) as worker,patch('subprocess.run',side_effect=AssertionError('FORBIDDEN_PROCESS')) as run,patch('subprocess.Popen',side_effect=AssertionError('FORBIDDEN_PROCESS')) as popen,patch('socket.socket.connect',side_effect=AssertionError('FORBIDDEN_NETWORK')) as network:
     result=core.host(dict(operation='plan',question=q,planId='f'*32),'unused')
     self.assertEqual(result['reason'],'UNSUPPORTED_CAPABILITY');self.assertEqual(result['state'],'INSUFFICIENT_FOR_REQUEST');self.assertEqual(worker.call_count+run.call_count+popen.call_count+network.call_count,0)
     self.assertFalse((work/'nl'/('f'*32)/'attempt.json').exists());self.assertFalse((work/'product-scopes').exists())
     isolation.append(dict(question=q,workerCalls=worker.call_count,processAttempts=run.call_count+popen.call_count,networkAttempts=network.call_count,authorizationReservationCreated=False))
 def test_old_scope_requires_fresh_identity(self):
  import product_nl_host as host
  with self.assertRaisesRegex(ValueError,'SEMANTIC_CONTRACT_STALE'):host.validate_scope(dict(semanticPolicy=dict(contractVersion='wps.smith.semantic-intent/1.0.0',policyVersion='wps.smith.semantic-policy/1.0.0',policySha256='7ca3d479000a58f09f0e34e0a97b2a1c39f2752fe20160c3a24353a47b0b5224')),'unused',{},0)
if __name__=='__main__':
 suite=unittest.defaultTestLoader.loadTestsFromTestCase(GraphContextTests);result=unittest.TextTestRunner(verbosity=1).run(suite)
 (OUT/'PYTHON-CONFORMANCE-ACTUAL.json').write_bytes((json.dumps(observed,indent=2)+'\n').encode())
 (OUT/'PYTHON-TARGETED-ACTUAL.json').write_bytes((json.dumps(dict(status='PASS' if result.wasSuccessful() else 'FAIL',testMethods=result.testsRun,semanticVectors=len(observed),isolation=isolation,failures=[str(x[1]) for x in result.failures],errors=[str(x[1]).replace(str(ROOT),'<repository>') for x in result.errors]),indent=2)+'\n').encode())
 sys.exit(0 if result.wasSuccessful() else 1)
