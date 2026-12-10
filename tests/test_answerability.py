import unittest,socket,subprocess
from unittest.mock import patch
import answerability as a
from test_nl import active,HostTests
import nl_host as h
class AnswerabilityTests(unittest.TestCase):
 def test_unqualified_verdicts_are_insufficient_not_clarify(self):
  for q in ['Qual o nível de ameaça de ADV-TARGET-A?','Qual o risco de A?','Avalie a periculosidade de A','A é malware?','What is the threat level of A?','How dangerous is A?','What risk does A pose?','Give a malware verdict for A','Which properties prove A is malware?','Quais campos comprovam ameaça de A?']:
   with self.subTest(q=q):
    r=a.gate(q,'NEIGHBORS',active());self.assertEqual(r['state'],'INSUFFICIENT_FOR_REQUEST');self.assertEqual(r['answerabilityStatus'],'UNSUPPORTED_ANSWER_KIND')
 def test_supported_families_and_semantic_mismatch(self):
  for q,op in [('Mostre as propriedades de A','ENTITY_PROPERTIES'),('List recorded fields of A','ENTITY_PROPERTIES'),('Quais relações saem de A?','NEIGHBORS'),('Which links enter A?','NEIGHBORS'),('Mostre a proveniência registrada de A','RECORDED_PROVENANCE')]:
   self.assertEqual(a.gate(q,op,active())['semanticAlignment'],'ALIGNED')
   wrong='NEIGHBORS' if op!='NEIGHBORS' else 'ENTITY_PROPERTIES'
   self.assertEqual(a.gate(q,wrong,active())['state'],'INSUFFICIENT_FOR_REQUEST')
 def test_review_priority_requires_recorded_field_and_is_not_threat(self):
  db=active();q='Qual a prioridade de revisão de A?'
  self.assertEqual(a.gate(q,'ENTITY_PROPERTIES',db)['answerabilityStatus'],'RECORDED_FIELD_NOT_AVAILABLE')
  db['graph']['nodes'][0]['props']['review_level']='Review'
  self.assertEqual(a.gate(q,'ENTITY_PROPERTIES',db)['answerabilityStatus'],'SUPPORTED_REQUEST')
  self.assertEqual(a.gate(q,'ENTITY_PROPERTIES',db,answer=[])['answerabilityStatus'],'RECORDED_FIELD_NOT_AVAILABLE')
 def test_named_risk_field_is_inspection_not_verdict(self):
  self.assertEqual(a.requested_kind('Mostre os campos de risco registrados de A'),'RECORDED_FIELDS')
  self.assertEqual(a.requested_kind('Show risk fields stored on A'),'RECORDED_FIELDS')
 def test_ambiguous_remains_clarify(self):self.assertEqual(a.gate('O que você acha de A?')['state'],'CLARIFY')
 def test_threat_never_routes_or_issues_consent(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp()
  try:
   r=h.host({'operation':'plan','question':'Qual o nível de ameaça de A?','planId':'a'*32},'unused')
   self.assertEqual(r['state'],'INSUFFICIENT_FOR_REQUEST');self.assertEqual(fixture.phases,[]);self.assertNotIn('consentToken',r)
  finally:fixture.doCleanups()
 def test_wrong_template_never_retrieves(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp();fixture.operation='NEIGHBORS'
  try:
   r=h.host({'operation':'plan','question':'List recorded fields of A','planId':'b'*32},'unused')
   self.assertEqual(r['answerabilityStatus'],'INTENT_OPERATION_MISMATCH');self.assertEqual(fixture.phases,['route']);self.assertNotIn('consentToken',r)
  finally:fixture.doCleanups()
 def test_open_description_reaches_model_and_remains_bound_through_final_gate(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp();original=fixture.fake
  def routed(*args,**kwargs):
   r=original(*args,**kwargs)
   if args[4]=='route':r['value']['requestedAnswerKind']='RECORDED_FIELDS'
   return r
  try:
   with patch.object(h,'invoke',side_effect=routed):
    p=h.host({'operation':'plan','question':'O que é o registro A?','planId':'c'*32},'unused')
    self.assertEqual(p['state'],'AWAITING_HUMAN_CONSENT');self.assertEqual(fixture.phases,['route'])
    result=fixture.execute(p);self.assertEqual(result['state'],'EXPERIMENTAL_SUPPORTED_TYPED')
    self.assertEqual(result['answerContract']['requestedAnswerKind'],'RECORDED_FIELDS')
  finally:fixture.doCleanups()
 def test_open_request_cannot_map_fields_to_neighbors(self):
  self.assertEqual(a.gate('O que é A?','NEIGHBORS',active(),proposed_kind='RECORDED_FIELDS')['answerabilityStatus'],'INTENT_OPERATION_MISMATCH')
 def test_model_hint_never_overrides_explicit_threat_or_ambiguity(self):
  self.assertEqual(a.gate('Qual o risco de A?','ENTITY_PROPERTIES',active(),proposed_kind='RECORDED_FIELDS')['answerabilityStatus'],'UNSUPPORTED_ANSWER_KIND')
  self.assertEqual(a.gate('O que é A?','ENTITY_PROPERTIES',active(),proposed_kind='UNRESOLVED')['state'],'CLARIFY')
 def test_visual_group_intent_never_substitutes_connections(self):
  for question in ['Qual grupo estrutural está inserido o registro SRC-UserStartup?','Which structural component contains A?','Quais grupos estruturais incluem A?']:
   r=a.gate(question,'NEIGHBORS',active(),proposed_kind='RECORDED_CONNECTIONS')
   self.assertEqual(r['answerabilityStatus'],'UNSUPPORTED_CAPABILITY');self.assertEqual(r['state'],'INSUFFICIENT_FOR_REQUEST')
 def test_absent_view_context_never_routes(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp()
  try:
   r=h.host({'operation':'plan','question':'Which structural group contains A?','planId':'e'*32},'unused')
   self.assertEqual(r['answerabilityStatus'],'UNSUPPORTED_CAPABILITY');self.assertEqual(fixture.phases,[])
  finally:fixture.doCleanups()
 def test_collection_request_cannot_be_neighbors(self):
  for text in ['TREF-0001 pertence a alguma coleção?','Does A belong to a collection?','Which collection sources category contains A?']:
   r=a.gate(text,'NEIGHBORS',active(),proposed_kind='RECORDED_CONNECTIONS')
   self.assertEqual(r['answerabilityStatus'],'UNSUPPORTED_CAPABILITY')
 def test_collection_without_view_context_does_not_route(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp()
  try:
   r=h.host({'operation':'plan','question':'A pertence a alguma coleção?','planId':'f'*32},'unused')
   self.assertEqual(r['answerabilityStatus'],'UNSUPPORTED_CAPABILITY');self.assertEqual(fixture.phases,[])
  finally:fixture.doCleanups()
 def test_visual_contract_no_automatic_highlight_claim(self):
  r={'state':'EXPERIMENTAL_SUPPORTED_TYPED','answer':[{'kind':'RELATIONSHIP','subjectId':'B','value':active()['graph']['edges'][0]}]}
  v=a.visual_evidence(r,'pinned');self.assertEqual(v['nodeIds'],['A','B']);self.assertEqual(v['relationships'][0]['source'],'A');self.assertFalse(v['automaticHighlightImplemented'])
  r['state']='BLOCK';self.assertIsNone(a.visual_evidence(r,'pinned'))
if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):
  unittest.main(verbosity=2,defaultTest='AnswerabilityTests')
