"""Synthetic lifecycle supervision. No child process, model or graph request."""
import contextlib,pathlib,tempfile,unittest
from types import SimpleNamespace
from unittest.mock import patch
import product_nl_host as host
import product_nl_runtime as core

class CancellationTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=pathlib.Path(self.temp.name);self.folder=self.root/'nl'/('a'*32);self.folder.mkdir(parents=True);(self.folder/'cancel').touch();self.p={'workRoot':self.root};self.selection={'operation':'plan','planId':self.folder.name}
 def transport(self,phase='route',**changes):
  value=dict(planId=self.folder.name,phase=phase,stopConfirmed=True,remainingJobProcesses=0,externalCompletionConfirmed=True);value.update(changes);core.save(self.folder,phase+'-transport.json',value)
 def result(self,code='USER_CANCELLED'):
  with patch.object(core,'profile',return_value=self.p):return host.cancelled_result(self.selection,'unused',code)
 def test_confirmed_planner_is_cancelled_and_next_request_independent(self):
  self.transport();result=self.result();self.assertEqual(result['state'],'CANCELLED');self.assertTrue(result['terminationConfirmed']);self.assertFalse((self.root/'blocked.json').exists());self.assertFalse(core.Cancel(self.root/'nl'/('b'*32)).is_set());self.assertEqual(self.result(),result)
 def test_model_drain_retains_existing_deadline_instead_of_killing_external_call(self):
  marker=self.folder/'model-active';marker.touch();self.assertFalse(core.DrainCancel(self.folder).is_set());self.assertTrue(core.Cancel(self.folder).is_set());marker.unlink();self.assertTrue(core.DrainCancel(self.folder).is_set())
 def test_zero_processes_does_not_override_unknown_external_completion(self):
  self.transport(externalCompletionConfirmed=False);self.assertFalse(self.result()['terminationConfirmed'])
 def test_remaining_process_or_observer_uncertainty_blocks(self):
  self.transport(stopConfirmed=False,remainingJobProcesses=1);self.assertEqual(self.result()['state'],'TECHNICAL_FAILURE')
 def test_existing_block_is_never_removed(self):
  self.transport();(self.root/'blocked.json').write_text('original');self.assertFalse(self.result()['terminationConfirmed']);self.assertEqual((self.root/'blocked.json').read_text(),'original')
 def test_retrieval_and_narrator_require_all_stage_conditions(self):
  for phase in ('route','retrieve','generate'):self.transport(phase)
  self.assertTrue(self.result()['terminationConfirmed']);self.assertEqual(len(self.result()['requiredTermination']),3)
 def test_mismatched_request_or_missing_transport_cannot_claim_ready(self):
  self.transport(planId='b'*32);self.assertFalse(self.result()['terminationConfirmed'])
 def test_cancel_before_worker_and_late_result_has_no_answer(self):
  result=self.result('CANCELLED_BEFORE_WORKER');self.assertEqual(result['state'],'CANCELLED');self.assertNotIn('answer',result);self.assertFalse(result['answerPromoted'])
 def test_consumption_is_not_reset_by_cancellation(self):
  self.transport();scope=self.root/'scope.json';scope.write_text('{"used":1,"expiresEpoch":100,"revoked":false}');before=scope.read_bytes();self.result();self.assertEqual(before,scope.read_bytes())
 def test_actual_invoke_cancellation_records_external_condition_without_block(self):
  (self.folder/'cancel').unlink();timing=SimpleNamespace(stage=lambda name:contextlib.nullcontext())
  def observed(*args,**kwargs):
   (self.folder/'model-active').touch();(self.folder/'cancel').touch();self.assertFalse(kwargs['cancel'].is_set());(self.folder/'model-active').unlink();return dict(stopConfirmed=True,remainingJobProcesses=0,exitCode=0,reason='USER_CANCELLED',stdout=b'',stderr=b'')
  from test_nl import active
  with patch.object(core,'run',side_effect=observed):
   with self.assertRaisesRegex(ValueError,'USER_CANCELLED'):core._invoke_measured(self.p,active(),self.folder,{'requestId':'test'},'route',timing,question='Read the properties of A')
  self.assertTrue(self.result()['terminationConfirmed']);self.assertFalse((self.root/'blocked.json').exists())

 def test_fresh_host_request_after_cancel_keeps_guard_and_uses_new_folder(self):
  self.transport();self.result()
  with patch.object(core,'profile',return_value=self.p),patch.object(core,'current',return_value={}),patch.object(core,'snapshot_of',return_value={}),patch.object(core.semantic,'decision',return_value=core.semantic.evaluate('Delete the recorded item A.',['A'])),patch.object(core,'AdmissionLedger'):
   result=core.host(dict(operation='plan',planId='b'*32,question='Delete the recorded item A.'),'unused')
  self.assertEqual(result['state'],'BLOCK');self.assertTrue((self.root/'nl'/('b'*32)/'planning-outcome.json').exists());self.assertFalse((self.root/'blocked.json').exists())

if __name__=='__main__':unittest.main()
