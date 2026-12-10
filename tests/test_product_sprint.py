"""Product sprint safety tests with synthetic inputs; network/processes forbidden."""
import copy,io,json,pathlib,socket,subprocess,tempfile,time,unittest,uuid
from types import SimpleNamespace
from unittest.mock import patch
import product_nl_host as product
import nl_host as core
import product_guided_worker as guided
import product_guided_host as guided_host
import test_nl as fixtures
from jsonschema import Draft202012Validator

class ScopedTests(unittest.TestCase):
    def setUp(self):
        fixtures.HostTests.setUp(self)
        for item in [patch.object(product.core,'validate_graph_identity',return_value=None),patch.object(product.core,'profile',return_value={'workRoot':self.work}),patch.object(product.core,'read_active',side_effect=lambda p:copy.deepcopy(self.a)),patch.object(product.core,'invoke',side_effect=self.fake)]:
            item.start();self.addCleanup(item.stop)
    def fake(self,*args,**kwargs):
        result=fixtures.HostTests.fake(self,*args,**kwargs)
        if args[4]=='retrieve':
            record=product.core.load(args[2],'plan.json')
            result['semanticBindingSha256']=product.core.semantic.digest(product.core.semantic.canonical(record['semanticBinding']))
        return result
    def proposal(self):
        q='Which nodes are connected to A?' if self.operation=='NEIGHBORS' else 'Read the properties of A'
        return product.core.host(dict(operation='plan',question=q,planId=uuid.uuid4().hex),'unused')
    def authorize(self):
        return product.execute(dict(operation='authorize_scope',approved=True,scope=product.SCOPE),'unused')
    def scoped(self,grant,plan):
        return product.execute(dict(operation='execute_scoped',scopeId=grant['scopeId'],scopeToken=grant['scopeToken'],planId=plan['planId'],consentToken=plan['consentToken']),'unused')
    def test_opt_in_metadata_does_not_infer_or_retrieve(self):
        grant=self.authorize();self.assertEqual(self.phases,[]);self.assertEqual(grant['maxExecutions'],20)
        self.assertAlmostEqual(grant['expiresEpoch']-time.time(),1800,delta=3)
    def test_explicit_opt_in_required(self):
        for approved in [False,1,'true',None]:
            with self.assertRaisesRegex(ValueError,'OPT_IN'):product.execute(dict(operation='authorize_scope',approved=approved,scope=product.SCOPE),'unused')
        self.assertEqual(self.phases,[])
    def test_scoped_execution_reuses_host_checks_and_audits(self):
        grant=self.authorize();plan=self.proposal();r=self.scoped(grant,plan)
        self.assertEqual(r['state'],'EXPERIMENTAL_SUPPORTED_TYPED');self.assertEqual(self.phases,['route','retrieve','generate'])
        audit=json.loads((self.work/'nl'/plan['planId']/'product-authorization.json').read_text())
        self.assertEqual(audit['questionSha256'],core.digest(plan['question'].encode()));self.assertEqual(audit['ordinal'],1)
        self.assertNotIn(grant['scopeToken'],json.dumps(audit))
    def test_forged_scope_token_never_retrieves(self):
        grant=self.authorize();plan=self.proposal();grant['scopeToken']='forged'
        with self.assertRaisesRegex(ValueError,'TOKEN'):self.scoped(grant,plan)
        self.assertEqual(self.phases,['route'])
    def test_expired_revoked_limit_and_changed_snapshot_fail_closed(self):
        for field,value in [('expiresEpoch',0),('revoked',True),('used',20),('snapshot',{})]:
            with self.subTest(field=field):
                grant=self.authorize();plan=self.proposal();path=product.scope_path({'workRoot':self.work},grant['scopeId']);raw=json.loads(path.read_text());raw[field]=value;path.write_bytes(core.canonical(raw))
                before=list(self.phases)
                with self.assertRaises(ValueError):self.scoped(grant,plan)
                self.assertEqual(self.phases,before)
    def test_revoke_and_manual_path_are_distinct(self):
        grant=self.authorize();product.execute(dict(operation='revoke_scope',scopeId=grant['scopeId'],scopeToken=grant['scopeToken']),'unused');plan=self.proposal()
        with self.assertRaisesRegex(ValueError,'REVOKED'):self.scoped(grant,plan)
        result=product.execute(dict(operation='execute',planId=plan['planId'],consentToken=plan['consentToken'],approved=True),'unused')
        self.assertEqual(result['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
    def test_failed_execution_consumes_slot_and_cannot_retry(self):
        grant=self.authorize();plan=self.proposal()
        with patch.object(product.core,'invoke',side_effect=ValueError('TEST_EXECUTION_FAILURE')):
            with self.assertRaises(ValueError):self.scoped(grant,plan)
        self.assertEqual(json.loads(product.scope_path({'workRoot':self.work},grant['scopeId']).read_text())['used'],1)
        with self.assertRaisesRegex(ValueError,'REPLAY'):self.scoped(grant,plan)
        self.assertEqual(self.phases,['route'])
    def test_tampered_plan_and_false_token_do_not_run(self):
        grant=self.authorize();plan=self.proposal();plan['consentToken']='bad'
        with self.assertRaises(ValueError):self.scoped(grant,plan)
        self.assertEqual(self.phases,['route'])
    def test_plan_created_before_scope_not_covered(self):
        plan=self.proposal();grant=self.authorize()
        with self.assertRaisesRegex(ValueError,'PREDATES'):self.scoped(grant,plan)
    def test_snapshot_revision_changed_blocks_existing_grant(self):
        grant=self.authorize();plan=self.proposal();self.a['snapshot']['revision']=9
        with self.assertRaisesRegex(ValueError,'SNAPSHOT'):self.scoped(grant,plan)
        self.assertEqual(self.phases,['route'])
    def test_cancelled_plan_does_not_retrieve(self):
        grant=self.authorize();plan=self.proposal();product.core.host(dict(operation='cancel',planId=plan['planId']),'unused')
        with self.assertRaisesRegex(ValueError,'CANCEL'):self.scoped(grant,plan)
        self.assertEqual(self.phases,['route'])
    def test_policy_and_clarify_never_autoexecute(self):
        self.authorize()
        for question in ['Delete A','What is connected to this node?']:
            r=product.execute(dict(operation='plan',question=question,planId=uuid.uuid4().hex),'unused')
            self.assertIn(r['state'],['BLOCK','CLARIFY']);self.assertNotIn('consentToken',r)
        self.assertNotIn('retrieve',self.phases)
    def test_invalid_scope_id_and_extra_fields(self):
        for scope_id in ['../x','x'*32,None]:
            with self.assertRaises(ValueError):product.scope_path({'workRoot':self.work},scope_id)
        with self.assertRaises(ValueError):product.execute(dict(operation='authorize_scope',approved=True,scope=product.SCOPE,write=True),'unused')

class GuidedTests(unittest.TestCase):
    def test_endpoint_rejects_non_guided_without_worker(self):
        with tempfile.TemporaryDirectory() as folder,patch.object(guided_host,'profile',return_value={'workRoot':pathlib.Path(folder)}),patch.object(guided_host,'run',side_effect=AssertionError('NO_WORKER')):
            with self.assertRaisesRegex(ValueError,'NOT_AVAILABLE'):guided_host.execute('unused',dict(operation='preflight',contractId=None,requestId='toy'))
    def test_worker_calls_scripted_controller_without_ollama(self):
        # Exercise the real worker orchestration, allowing only a fake version command.
        a=fixtures.active(); snapshot=core.snapshot_of(a);ledger=core.AdmissionLedger(snapshot,protocol='wps.relate.bridge/0.2')
        request=ledger.issue('toy-guided','investigate_guided',contract_id='S01');key=b'K'*32
        ticket=core.sign(dict(request=request,snapshot=snapshot.__dict__,profilePath='unused',active=a),key)
        payload=dict(admittedRows=[dict(templateId='TOY_TEMPLATE',querySha256='a'*64,rowsSha256=core.digest(core.canonical([{'value':'synthetic'}])),rows=[{'value':'synthetic'}],sourcePointers=[])],integrity=dict(database_sha256_before='a'*64,database_sha256_after='a'*64,original_sha256_before='b'*64,original_sha256_after='b'*64))
        receipt=SimpleNamespace(copy_payload=lambda:payload)
        rendered=dict(protocol='wps.relate.rendered-evidence/0.1',requestId=request['requestId'],contractId='S01',snapshotId=snapshot.snapshot_id,snapshotSha256=snapshot.snapshot_sha256,semanticState='SUPPORTED_LIMITED',text='Synthetic controller result',facts={},citations=[],evidenceKind='Structural',rowHashes=[],origin='ScriptedControl',agentSuccess=False,rendererVersion='0.1.0')
        calls=[]
        def investigate(*args,**kwargs):
            calls.append(kwargs);self.assertIs(kwargs['scripted'],True);self.assertNotIn('planner_factory',kwargs);return receipt
        stdin=SimpleNamespace(buffer=io.BytesIO(core.canonical(ticket)));stdout=io.StringIO()
        with tempfile.TemporaryDirectory() as folder,patch.object(guided,'profile',return_value={'workRoot':pathlib.Path(folder),'model':'gemma3:4b'}),patch.object(guided,'context_of',return_value=(None,[SimpleNamespace(TEMPLATE_TO_ALIAS={'TOY_TEMPLATE':'T01'}),None,None,None,{}])),patch.object(guided,'investigate',side_effect=investigate),patch.object(guided,'render',return_value=rendered),patch.object(guided,'documents_of',return_value=None),patch.object(guided.subprocess,'run',return_value=SimpleNamespace(returncode=0,stdout='Relate v1.2.0\n')),patch.object(guided.sys,'stdin',stdin),patch.object(guided.sys,'stdout',stdout),patch.dict('os.environ',WPS_DELEGATION_KEY=key.hex()):
            try:guided.main()
            except Exception as error:
                def leaves(e):
                    if getattr(e,'context',None):
                        return [v for c in e.context for v in leaves(c)]
                    return [str(list(getattr(e,'absolute_path',[])))+': '+str(getattr(e,'message',type(e).__name__))[:180]]
                self.fail('Schema: '+'; '.join(leaves(error.context[2] if getattr(error,'context',None) and len(error.context)>2 else error)))
        r=json.loads(stdout.getvalue())['response']['result'];self.assertEqual(len(calls),1)
        self.assertEqual(r['provenance']['model'],{'participation':'NONE','modelCalls':0});self.assertEqual(r['terminal']['modelParticipation'],'DeterministicTemplateSequence')
        schema=json.loads((core.ROOT/'relate-preview/protocol/product-guided-response.schema.json').read_text());Draft202012Validator(schema).validate(json.loads(stdout.getvalue())['response'])
    def test_product_schema_excludes_ai_attribution(self):
        schema=json.loads((core.ROOT/'relate-preview/protocol/product-guided-response.schema.json').read_text())
        constants=[]
        def visit(x):
            if isinstance(x,dict):
                if 'const' in x:constants.append(x['const'])
                for v in x.values():visit(v)
            elif isinstance(x,list):
                for v in x:visit(v)
        visit(schema);self.assertIn('DeterministicTemplateSequence',constants);self.assertIn('Scripted',constants);self.assertNotIn('OllamaSelectedActions',constants)
        Draft202012Validator.check_schema(schema)

if __name__=='__main__':
    with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):
        unittest.main(verbosity=2)
