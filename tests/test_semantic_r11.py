"""Independent R1.1 PT/EN regressions. No benchmark bank reads or model calls."""
import copy,socket,subprocess,unittest
from unittest.mock import patch
import nl_contract as n
import nl_host as h
from test_nl import active,plan
class SemanticR11Tests(unittest.TestCase):
 def test_universal_either_direction_is_union(self):
  for q in ['Retrieve every neighbor of A from either direction.',
            'List all neighbors of B in either direction.',
            'Mostre todos os vizinhos de A em qualquer direção.']:
   subject='B' if ' of B' in q else 'A'
   with self.subTest(q=q):
    self.assertEqual(n.explicit_direction(q,subject),'BOTH')
    self.assertEqual(n.validate_plan(q,plan('NEIGHBORS',subject,'BOTH'),active())['status'],'PLAN')
 def test_union_does_not_erase_real_alternatives_negation_or_conflict(self):
  for q in ['Choose either incoming links to A or outgoing links from A.',
            'All neighbors of A in either direction, or only incoming links to A?',
            'Not all neighbors of A in either direction.',
            'All neighbors of A in either direction, but only outbound links from A.',
            'Todos os vizinhos de A em qualquer direção ou só relações de entrada de A?',
            'Não mostre todos os vizinhos de A em qualquer direção.']:
   with self.subTest(q=q):self.assertEqual(n.explicit_direction(q,'A'),'AMBIGUOUS')
 def test_named_origin_and_unknown_receivers_are_not_multiple_subjects(self):
  for q,subject in [('Quais registros recebem ligações da B?','B'),
                    ('Quais nós recebem arestas de A?','A'),('Which records receive links from B?','B')]:
   with self.subTest(q=q):
    roles=h.connection_roles(q,subject);self.assertEqual(roles['direction'],'OUT');self.assertEqual(roles['sourceRole'],'SUBJECT');self.assertEqual(roles['targetRole'],'QUERY_RESULT')
    self.assertEqual(n.explicit_subjects(q,active()),[subject])
 def test_prompt_explains_receivers_and_keeps_clarify_schema(self):
  prompt,system=h.route_prompt('Quais registros recebem ligações da B?',active())
  self.assertEqual(prompt['hostReferenceContext']['connectionRoles']['sourceRole'],'SUBJECT')
  self.assertIn('query results, not unresolved subjects',system)
  self.assertIn('de/do/da',system)
  self.assertTrue(any(b['properties']['status']['enum']==['CLARIFY'] for b in h.route_format('Quais registros recebem ligações da B?',active())['anyOf']))
 def test_clarify_is_preserved_not_converted_to_plan(self):
  proposal=dict(plan('NEIGHBORS','B','IN'),status='CLARIFY',requestedAnswerKind='UNRESOLVED');original=copy.deepcopy(proposal)
  result=h.validate_routed_plan('Quais registros recebem ligações da B?',proposal,active())
  self.assertEqual(result['status'],'CLARIFY');self.assertEqual(result['reason'],'MODEL_REQUESTED_CLARIFY');self.assertEqual(proposal,original)
 def test_out_in_contrast_and_wrong_plan_stays_blocked(self):
  for q,d in [('Exiba os registros que recebem ligações de A.','OUT'),('Mostre as relações que chegam ao A.','IN'),('List outbound edges from A.','OUT'),('List inbound links to A.','IN')]:
   with self.subTest(q=q):
    self.assertEqual(n.explicit_direction(q,'A'),d)
    self.assertEqual(n.validate_plan(q,plan('NEIGHBORS','A',d),active())['status'],'PLAN')
    self.assertEqual(n.validate_plan(q,plan('NEIGHBORS','A','IN' if d=='OUT' else 'OUT'),active())['status'],'CLARIFY')
if __name__=='__main__':
 with patch.object(socket,'socket',side_effect=AssertionError('NETWORK_FORBIDDEN')),patch.object(subprocess,'Popen',side_effect=AssertionError('PROCESS_FORBIDDEN')):unittest.main()
