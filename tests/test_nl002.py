"""Offline host checks, not measurements of model interpretation accuracy."""
import copy,json,unittest,socket,subprocess
from unittest.mock import patch
from types import SimpleNamespace
import nl_contract as n
import query_library as q
import native_query_safety as native
import nl_host as host
from test_nl import active,plan
class NL002Tests(unittest.TestCase):
 def test_proposal_schema_binds_explicit_direction_before_consent(self):
  for text,d in [('Quais registros recebem conexões do A?','OUT'),('De quais registros A recebe conexões?','IN'),('Quais registros estão ligados ao A?','BOTH')]:
   branches=host.route_format(text,active())['anyOf']
   neighbor=next(b for b in branches if b['properties']['status']['enum']==['PLAN'] and b['properties']['operation']['enum']==['NEIGHBORS'])
   self.assertEqual(neighbor['properties']['direction']['enum'],[d])
  self.assertEqual(host.ROUTE_SCHEMA['properties']['direction']['enum'],['IN','OUT','BOTH'])
 def test_ambiguous_proposal_schema_does_not_guess(self):
  for text in ['Quais relações não chegam a A?','Mostre os campos de A','Show A or B']:
   branches=host.route_format(text,active())['anyOf']
   neighbor=next(b for b in branches if b['properties']['status']['enum']==['PLAN'] and b['properties']['operation']['enum']==['NEIGHBORS'])
   self.assertEqual(neighbor['properties']['direction']['enum'],['IN','OUT','BOTH'])
 def test_five_templates_hashes_and_limits(self):
  self.assertEqual(len(q.library()),5)
  for t in q.library():
   self.assertFalse(t['nativeCandidate']['enabled'])
   self.assertEqual(n.digest(t['nativeCandidate']['cypher'].encode()),t['nativeCandidate']['sha256'])
 def test_retrieval_ranks_intent_and_direction_before_model(self):
  self.assertEqual(q.candidates('Para quais nós A aponta?',active())[0]['templateId'],'neighbors-out')
  self.assertEqual(q.candidates('Mostre os campos de A',active())[0]['operation'],'ENTITY_PROPERTIES')
  self.assertEqual(q.candidates('Show the source pointer for A',active())[0]['operation'],'RECORDED_PROVENANCE')
 def test_schema_reports_effective_property_types(self):
  self.assertEqual(n.schema(active())['propertyTypes']['id'],['str'])
 def test_library_tamper_rejected(self):
  with patch.object(q.Path,'read_bytes',return_value=b'{}'):
   with self.assertRaisesRegex(ValueError,'LIBRARY_CHANGED'):q.library()
 def test_host_direction_cases_not_operation_keywords(self):
  for question,d in [('Quais registros recebem conexões do A?','OUT'),('Para quais nós A aponta?','OUT'),('De quais registros A recebe conexões?','IN'),('Quais conexões chegam ao A?','IN'),('Quais registros estão ligados ao A?','BOTH'),('Which nodes receive links from A?','OUT'),('From which records does A receive links?','IN')]:
   with self.subTest(question=question):
    self.assertEqual(n.explicit_direction(question,'A'),d)
    self.assertEqual(n.validate_plan(question,plan('NEIGHBORS','A',d),active())['status'],'PLAN')
 def test_template_parameter_bound_to_subject(self):
  a=active();p=q.bind(n.validate_plan('Show A',plan('NEIGHBORS','A','OUT'),a),a)
  self.assertEqual(p['templateId'],'neighbors-out');self.assertEqual(p['parameters'],{'subjectId':'A'})
  changed=dict(p,parameters={'subjectId':'B'})
  self.assertNotEqual(q.bind(changed,a),changed)
 def test_schema_rejected(self):
  a=active();a['snapshot']['corpus_id']='foreign'
  with self.assertRaises(ValueError):q.candidates('Show A',a)
 def test_native_not_qualified_even_for_approved_template(self):
  with self.assertRaisesRegex(ValueError,'NOT_QUALIFIED'):native.prepare('neighbors-out',{'subjectId':'A'})
  for params in [{'subjectId':1},{'subjectId':'A','cypher':'DELETE n'}]:
   with self.assertRaises(ValueError):native.prepare('neighbors-out',params)
 def test_write_classification_rejected(self):
  for summary in [SimpleNamespace(query_type='w',counters={}),SimpleNamespace(query_type='r',counters={'nodes_created':1})]:
   with self.assertRaises(ValueError):native.require_read_summary(summary)
 def test_summary_only_supported_scope_not_global(self):
  p=plan('NEIGHBORS','A','OUT');p['maxRows']=32;f=n.facts(p,active()['graph']['nodes'],active()['graph']['edges'])
  r=n.assess({'claims':[{'factId':f[0]['factId'],'value':f[0]['value']}],'limitations':n.LIMITS},f)
  result=q.summarize(r,p,'Liste as relações de A')
  self.assertIn('1 relações',result['text']);self.assertIn('LINK: 1',result['text']);self.assertFalse(result['globalCompleteness'])
  r['state']='BLOCK';self.assertIsNone(q.summarize(r,p,'Liste A'))
 def test_summary_does_not_hide_partial_coverage(self):
  r={'state':'EXPERIMENTAL_SUPPORTED_TYPED','answer':[],'coverage':{'used':0,'retrieved':2}}
  self.assertFalse(q.summarize(r,plan(),'Show A')['completeWithinRetrievedScope'])
if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):unittest.main(verbosity=2)
