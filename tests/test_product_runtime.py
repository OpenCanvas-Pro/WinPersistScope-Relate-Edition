"""Runtime integration tests: mocked local transport only; no inference/query."""
import copy,io,json,pathlib,socket,subprocess,tempfile,unittest
from types import SimpleNamespace
from unittest.mock import patch
import nl_contract as contract
import product_nl_runtime as runtime
import product_runtime_budget as budget
import test_nl as fixture

class RuntimeTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.folder=pathlib.Path(self.temp.name);self.calls=[]
        self.response=dict(model=runtime.MODEL,done=True,done_reason='stop',prompt_eval_count=4050,eval_count=90,message={'content':json.dumps(dict(fixture.plan(),requestedAnswerKind='RECORDED_FIELDS'))})
        def endpoint(path,api,**kwargs):self.calls.append(copy.deepcopy(api));return copy.deepcopy(self.response)
        self.lib=SimpleNamespace(endpoint=endpoint,digest=lambda model:runtime.MODEL_SHA)
        self.bridge=SimpleNamespace(gate=SimpleNamespace(__file__='fake.py',resolve=lambda q:{'decision':'ALLOW'}))
    def route(self,observed=8192):
        trace=budget.ProductTrace();body={'question':'Show recorded properties of A','request':{'id':'toy'}}
        with patch.object(runtime,'model_preflight',return_value=(self.lib,None,None)),patch.object(runtime,'sha',return_value='158bb65b74c9eb58b4db3dcd3363047426c75d79b3507affe70df3063bc48f52'),patch.dict('sys.modules',f115_m4_bridge=self.bridge),patch.object(runtime,'observe_runtime',return_value={'observedContext':observed,'observedContextStatus':'OBSERVED' if observed else 'NOT_OBSERVED'}):
            self.trace=trace
            return runtime._worker_measured(body,fixture.active(),'route',self.folder,b'K'*32,trace)
    def test_actual_planner_wire_has_explicit_8192_and_1000(self):
        self.route();self.assertEqual(self.calls[0]['options'],{'temperature':0,'num_ctx':8192,'num_predict':1000});self.assertEqual(runtime.GEN_OPTIONS,{'temperature':0,'num_predict':1000})
    def test_token_limit_captures_stage_reason_and_counts_without_retry(self):
        self.response['done_reason']='length'
        with self.assertRaisesRegex(ValueError,'TOKEN_LIMIT'):self.route()
        self.assertEqual(len(self.calls),1);r=self.trace.data()['runtime'];self.assertEqual((r['stage'],r['completionReason'],r['inputTokens'],r['outputTokens']),('Planner','length',4050,90));self.assertFalse((self.folder/'model-active').exists())
    def test_observed_mismatch_refuses_and_missing_stays_unknown(self):
        with self.assertRaisesRegex(ValueError,'CONTEXT_MISMATCH'):self.route(4096)
        self.assertFalse((self.folder/'model-active').exists());self.route(None);self.assertIsNone(self.trace.runtime['observedContext'])
    def test_large_narrator_payload_is_deterministic_and_exact_no_model_call(self):
        facts=[dict(factId='fact-1',kind='PROPERTY',subjectId='A',field='details',value='X'*9000)]
        trace=budget.ProductTrace();body={'question':'Show A','facts':facts,'request':{'id':'toy'}}
        with patch.object(runtime,'model_preflight',side_effect=AssertionError('MODEL_FORBIDDEN')):
            response=runtime._worker_measured(body,fixture.active(),'generate',self.folder,b'K'*32,trace)
        self.assertEqual(response['body']['rendering'],'DETERMINISTIC_ADMITTED_CLAIMS')
        self.assertEqual(contract.assess(response['body']['value'],facts)['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
        self.assertFalse(trace.model_attempted);self.assertEqual(trace.runtime['budgetStatus'],'MODEL_CALL_WITHHELD_FOR_BUDGET')
    def test_separate_budget_accounts_input_framing_and_output(self):
        factory=lambda q,f:({},'short',{})
        facts=[dict(factId='toy-1',value=False)]
        info,value=budget.prepare_generation('Toy',facts,factory,runtime.model_options('generate'))
        self.assertIsNone(value);self.assertEqual(info['requestedOutputLimit'],4096);self.assertLessEqual(info['inputUtf8Bytes']+info['framingAllowance']+info['requestedOutputLimit'],8192)
        self.assertEqual(info['budgetMethod'],'CONSERVATIVE_BYTE_ESTIMATE_NOT_TOKENIZER_VERIFIED')
    def test_observation_matches_exact_model_and_digest_fixed_loopback(self):
        response=io.BytesIO(json.dumps({'models':[dict(name=runtime.MODEL,digest=runtime.MODEL_SHA,context_length=8192)]}).encode())
        client=SimpleNamespace(open=lambda req,**kw:response)
        result=budget.observe_runtime(SimpleNamespace(CLIENT=client),runtime.MODEL,runtime.MODEL_SHA);self.assertEqual(result['observedContext'],8192)
    def test_observation_missing_field_never_infers_allocation(self):
        response=io.BytesIO(json.dumps({'models':[dict(name=runtime.MODEL,digest=runtime.MODEL_SHA)]}).encode())
        result=budget.observe_runtime(SimpleNamespace(CLIENT=SimpleNamespace(open=lambda *a,**kw:response)),runtime.MODEL,runtime.MODEL_SHA);self.assertIsNone(result['observedContext']);self.assertEqual(result['observedContextStatus'],'NOT_OBSERVED')
    def test_actual_narrator_request_has_separate_reserve(self):
        facts=[dict(factId='toy-1',kind='PROPERTY',subjectId='A',field='flag',value=False)]
        self.response.update(prompt_eval_count=1500,message={'content':json.dumps({'claims':[{'factId':'toy-1','value':False}],'limitations':contract.LIMITS})})
        trace=budget.ProductTrace();body={'question':'Show A','facts':facts,'request':{'id':'toy'}}
        with patch.object(runtime,'model_preflight',return_value=(self.lib,None,None)),patch.object(runtime,'sha',return_value='158bb65b74c9eb58b4db3dcd3363047426c75d79b3507affe70df3063bc48f52'),patch.dict('sys.modules',f115_m4_bridge=self.bridge),patch.object(runtime,'observe_runtime',return_value={'observedContext':8192}):
            result=runtime._worker_measured(body,fixture.active(),'generate',self.folder,b'K'*32,trace)
        self.assertEqual(len(self.calls),1);self.assertEqual(self.calls[0]['options']['num_predict'],4096);self.assertEqual(trace.runtime['stage'],'Narrator')
        self.assertEqual(contract.assess(result['body']['value'],facts)['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
    def test_small_narrator_uses_separate_wire_budget(self):
        self.assertEqual(runtime.model_options('generate'),{'temperature':0,'num_ctx':8192,'num_predict':4096})

if __name__=='__main__':
    with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):unittest.main(verbosity=2)
