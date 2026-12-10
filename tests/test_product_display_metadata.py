"""Display metadata only; zero model/process/query calls."""
import json,pathlib,socket,subprocess,tempfile,unittest
from unittest.mock import patch
import product_nl_host as h
class MetadataTests(unittest.TestCase):
 def setUp(self):
  self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=pathlib.Path(self.temp.name)
  self.patch=patch.object(h.core,'profile',return_value={'workRoot':self.root});self.patch.start();self.addCleanup(self.patch.stop)
  self.plan='a'*32;self.folder=self.root/'nl'/self.plan;self.folder.mkdir(parents=True)
 def test_zero_retrieval_requires_actual_publication_record(self):
  v=h.diagnostics({'planId':self.plan},'unused');self.assertEqual(v['retrieval']['status'],'NOT_OBSERVED');self.assertIsNone(v['admittedFactCount'])
  h.core.save(self.folder,'publication.json',dict(protocol='wps.relate.nl-host-evidence/1',backendExecution='LIVE_READ_ONLY',facts=[],snapshot={'id':'toy'}))
  v=h.diagnostics({'planId':self.plan},'unused');self.assertEqual(v['retrieval'],{'status':'HOST_ADMITTED','factCount':0,'snapshot':{'id':'toy'}})
 def test_corrupt_publication_never_yields_a_zero_result_attestation(self):
  h.core.save(self.folder,'publication.json',dict(facts=[]));(self.folder/'publication.json').write_text('{"facts":["altered"]}')
  self.assertEqual(h.diagnostics({'planId':self.plan},'unused')['status'],'NOT_OBSERVED')
 def test_remaining_uses_host_record_and_rejects_false_token(self):
  path=h.scope_path({'workRoot':self.root},'b'*32);path.parent.mkdir();record=dict(scope=h.SCOPE,used=7,tokenSha256=h.core.digest(b'toy-token'),expiresEpoch=42,revoked=False);path.write_bytes(h.core.canonical(record));before=path.read_bytes()
  v=h.scope_status({'scopeId':'b'*32,'scopeToken':'toy-token'},'unused');self.assertEqual((v['remaining'],v['used'],v['expiresEpoch']),(13,7,42));self.assertEqual(path.read_bytes(),before)
  self.assertIsNone(h.scope_status({'scopeId':'b'*32,'scopeToken':'bad'},'unused'))
 def test_lifecycle_exposes_observation_without_fabricated_stop(self):
  h.core.save(self.folder,'retrieve-transport.json',{'stopConfirmed':False,'remainingJobProcesses':1,'reason':'TEST'})
  v=h.diagnostics({'planId':self.plan},'unused');self.assertFalse(v['lifecycle'][0]['stopConfirmed']);self.assertEqual(v['lifecycle'][0]['remainingJobProcesses'],1)
if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):unittest.main(verbosity=2)
