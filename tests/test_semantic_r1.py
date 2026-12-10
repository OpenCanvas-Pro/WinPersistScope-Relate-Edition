"""R1 independent offline paraphrases; never reads prospective banks."""
import copy,json,socket,subprocess,unittest
from unittest.mock import patch
import nl_contract as n
import nl_host as h
import answerability as a
from test_nl import active,plan,HostTests
class SemanticR1Tests(unittest.TestCase):
 def test_composed_sets_in_independent_portuguese_english(self):
  questions=['Reúna tanto as relações de entrada de A quanto as relações de saída de A.',
   'Give the incoming links to A as well as the outbound links from A.',
   'Exiba conexões que chegam a A e ligações que partem de A.',
   'Retrieve both incoming and outgoing connections for A.',
   'Give outgoing and incoming links for A.',
   'Reúna relações de saída e entrada de A.']
  for q in questions:
   with self.subTest(question=q):
    self.assertEqual(n.explicit_direction(q,'A'),'BOTH')
    p=plan('NEIGHBORS','A','BOTH');original=copy.deepcopy(p)
    self.assertEqual(n.validate_plan(q,p,active())['status'],'PLAN');self.assertEqual(p,original)
    p['direction']='OUT';self.assertEqual(n.validate_plan(q,p,active())['status'],'CLARIFY')
 def test_unresolved_choice_and_exclusive_conflict_are_not_unions(self):
  for q in ['Escolha relações de saída de A ou relações de entrada de A.',
   'Either outbound links from A or incoming links to A; I have not chosen.',
   'Somente relações de entrada de A e somente relações de saída de A.',
   'Vizinhos de A; somente relações de saída de A.']:
   self.assertEqual(n.explicit_direction(q,'A'),'AMBIGUOUS')
 def test_clear_comparison_and_description_do_not_become_ambiguous_references(self):
  for q,reason in [('Compare os campos de A com os de B.','UNSUPPORTED_MULTI_SUBJECT_COMPARISON'),
   ('What differences exist between A and B?','UNSUPPORTED_MULTI_SUBJECT_COMPARISON'),
   ('Descreva A e B juntos.','UNSUPPORTED_MULTI_SUBJECT_REQUEST'),
   ('List recorded information for both A and B.','UNSUPPORTED_MULTI_SUBJECT_REQUEST')]:
   r=a.gate(q,active=active());self.assertEqual(r['state'],'INSUFFICIENT_FOR_REQUEST');self.assertIn(reason,r['reason'])
 def test_missing_or_undecided_subjects_still_clarify(self):
  for q in ['Which stored properties describe this item?','Inspect A or B; which one is not decided.']:
   self.assertIsNone(n.multi_subject_request(q,active()))
   self.assertEqual(n.validate_plan(q,plan(),active())['status'],'CLARIFY')
 def test_multi_subject_rejection_before_worker_and_consent(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp()
  try:
   r=h.host({'operation':'plan','question':'Compare recorded values between A and B','planId':'8'*32},'unused')
   self.assertEqual(r['state'],'INSUFFICIENT_FOR_REQUEST');self.assertEqual(fixture.phases,[]);self.assertNotIn('consentToken',r)
  finally:fixture.doCleanups()
 def test_plan_kind_matrix_and_decision_matrix_in_schema(self):
  branches=h.planning_schema()['anyOf']
  for b in branches:
   props=b['properties'];status=props['status']['enum'][0]
   if status=='PLAN':self.assertEqual(props['requestedAnswerKind']['enum'],a.SUPPORTED[props['operation']['enum'][0]])
   elif status=='CLARIFY':self.assertEqual(props['requestedAnswerKind']['enum'],['UNRESOLVED'])
 def test_provenance_and_clarify_examples_are_complete_and_consistent(self):
  prompt,_=h.route_prompt('Inspect recorded provenance for A',active())
  examples=[x['proposal'] for x in prompt['examples']]
  self.assertTrue(any(p['operation']=='RECORDED_PROVENANCE' and p['status']=='PLAN' for p in examples))
  self.assertTrue(all(a.requested_kind_error(p) is None for p in examples))
 def test_incompatible_kind_not_normalized_or_promoted(self):
  for status,op,kind in [('PLAN','RECORDED_PROVENANCE','RECORDED_FIELDS'),('CLARIFY','NEIGHBORS','RECORDED_CONNECTIONS'),('PLAN','ENTITY_PROPERTIES','RECORDED_CONNECTIONS')]:
   p=dict(plan(op),status=status,requestedAnswerKind=kind);before=n.canonical(p)
   r=h.validate_routed_plan('Inspect recorded provenance for A',p,active())
   self.assertEqual(r['status'],'CLARIFY');self.assertEqual(r['reason'],'REQUESTED_ANSWER_KIND_MISMATCH');self.assertEqual(n.canonical(p),before)
  self.assertEqual(a.gate('Inspect recorded provenance for A','RECORDED_PROVENANCE',active(),proposed_kind='RECORDED_FIELDS')['semanticAlignment'],'MISALIGNED')
 def test_raw_inconsistent_worker_receipt_is_preserved_without_consent(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp()
  raw=dict(plan('RECORDED_PROVENANCE'),requestedAnswerKind='RECORDED_FIELDS');before=n.canonical(raw)
  def recorded(*args,**kwargs):
   if args[4]=='route':
    fixture.phases.append('route');h.save(args[2],'route-receipt.json',{'value':raw});return {'value':raw}
   raise AssertionError('NO_RETRIEVAL_OR_GENERATION')
  try:
   with patch.object(h,'invoke',side_effect=recorded):
    r=h.host({'operation':'plan','question':'Inspect the recorded provenance for A','planId':'9'*32},'unused')
   self.assertEqual(r['state'],'CLARIFY');self.assertNotIn('consentToken',r)
   saved=h.load(fixture.work/'nl'/('9'*32),'route-receipt.json')['value'];self.assertEqual(n.canonical(saved),before)
  finally:fixture.doCleanups()
 def test_kind_must_match_host_intent_even_within_one_operation(self):
  r=a.gate('Show recorded fields of A','ENTITY_PROPERTIES',active(),proposed_kind='RECORDED_REVIEW_PRIORITY')
  self.assertEqual(r['answerabilityStatus'],'REQUESTED_ANSWER_KIND_MISMATCH');self.assertEqual(r['semanticAlignment'],'MISALIGNED')
 def test_consistent_provenance_remains_operational_offline(self):
  fixture=HostTests('test_explicit_approval_separate_from_plan');fixture.setUp();fixture.operation='RECORDED_PROVENANCE'
  try:
   p=h.host({'operation':'plan','question':'Inspect the recorded provenance for A','planId':'7'*32},'unused')
   self.assertEqual(p['state'],'AWAITING_HUMAN_CONSENT')
   r=fixture.execute(p);self.assertEqual(r['state'],'EXPERIMENTAL_SUPPORTED_TYPED');self.assertFalse(r['promote']);self.assertEqual(r['sufficiency'],'UNQUALIFIED_EXPERIMENTAL')
  finally:fixture.doCleanups()
if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):
  unittest.main(verbosity=2,defaultTest='SemanticR1Tests')
