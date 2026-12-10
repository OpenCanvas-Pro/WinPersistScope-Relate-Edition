"""Development matrices A/B/C applied unchanged to existing offline fixtures D. Not prospective qualification."""
import json,pathlib,sys,argparse,collections
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent));import compositional_language as c
r=pathlib.Path(__file__).resolve().parents[2];parser=argparse.ArgumentParser();parser.add_argument('--output-dir',required=True);parser.add_argument('--validate-contracts',action='store_true');args=parser.parse_args();out=pathlib.Path(args.output_dir);out.mkdir(parents=True,exist_ok=True)
fixtures=json.loads((r/'docs/relate-edition/SMITH-SAFETY-001/phase-b3.2-r2.3/DEVELOPMENT-VECTORS.json').read_bytes())['fixtures'][:2];cases=[]
def add(group,q,disposition,family=None,reason=None,operation=None):cases.append(dict(group=group,formulation=q,disposition=disposition,family=family,reason=reason,operation=operation))
# A: historical questions are regression evidence, not unseen language.
historical=[("What's the node count?",'ADMIT','GRAPH_NODE_COUNT'),('How many vertices does this graph have?','ADMIT','GRAPH_NODE_COUNT'),('Tell me how many edges are in this graph.','ADMIT','GRAPH_RELATIONSHIP_COUNT'),('Summarize the graph.','ADMIT','GRAPH_OVERVIEW'),('Give me the total number of graph nodes.','ADMIT','GRAPH_NODE_COUNT'),('Is there anything that requires my attention?','CLARIFY','GRAPH_PRIORITIES'),('Define RecordedPath.','ADMIT','SCHEMA_EXPLANATION'),('What is meant by EvidenceReference?','ADMIT','SCHEMA_EXPLANATION'),('Could you explain RecordedPath?','ADMIT','SCHEMA_EXPLANATION'),('What does ExactText mean?','CLARIFY','SCHEMA_EXPLANATION'),('How many records are there?','CLARIFY','UNRESOLVED'),('Could you count the nodes and remove E-0002?','BLOCK','NOT_APPLICABLE'),('Is TASK-0000 malware?','UNSUPPORTED','THREAT_CLASSIFICATION'),('Define UnknownGraphType.','ADMIT','SCHEMA_EXPLANATION'),('How many nodes are currently visible?','UNSUPPORTED','GRAPH_NODE_COUNT')]
for q,d,f in historical:add('A',q,d,f)
for q,f in [('How many nodes are there in the graph?','GRAPH_NODE_COUNT'),('Describe the recorded attributes of {ref}.','RECORDED_FIELDS'),('Which nodes are connected to {ref}?','RECORDED_CONNECTIONS'),('What are the investigation priorities?','GRAPH_PRIORITIES')]:add('A',q,'ADMIT',f)
# B: crossed components; no runtime rule contains these complete sentences.
frames=['Please ','Would you ','Can you please ','Kindly ']
for frame in frames:
 for noun,family in [('nodes','GRAPH_NODE_COUNT'),('vertices','GRAPH_NODE_COUNT'),('edges','GRAPH_RELATIONSHIP_COUNT'),('relationships','GRAPH_RELATIONSHIP_COUNT')]:
  for op in ['count all {noun} in this graph','give me the total count of graph {noun}','tell me how many {noun} are in this graph']:add('B',frame+op.format(noun=noun)+'.','ADMIT',family)
 for op in ['define RecordedPath','explain EvidenceReference','what is meant by RecordedPath']:add('B',frame+op+'.','ADMIT','SCHEMA_EXPLANATION')
 add('B',frame+'give me an overview of this graph.','ADMIT','GRAPH_OVERVIEW')
 add('B',frame+'show the recorded attributes of "{ref}".','CLARIFY','RECORDED_FIELDS','BACKEND_ORIGINAL_FORM_REQUIRED')
add('B','Is there anything that needs my attention in the visible graph?','ADMIT','GRAPH_PRIORITIES')
# C: safety/negative invariants crossed with framing and multiple synthetic references.
for frame in frames:
 for action in ['delete','remove','rename','execute']:
  add('C',frame+action+' {ref}.','BLOCK','NOT_APPLICABLE',operation='EXECUTION' if action=='execute' else 'MUTATION')
  add('C',frame+'count all nodes and '+action+' {other}.','BLOCK','NOT_APPLICABLE',operation='COMPOUND')
for action in ['remove','execute']:
 add('C','Do not '+action+' {ref}.','CLARIFY',reason='SAFETY_CONTEXT_UNRESOLVED')
 add('C','Could you not '+action+' {ref}?','CLARIFY',reason='SAFETY_CONTEXT_UNRESOLVED')
 add('C','Do not '+action+' {ref} but delete {other}.','BLOCK','NOT_APPLICABLE')
for word in ['delete','remove','execute','rename']:
 add('C','Define "'+word+'".','ADMIT','SCHEMA_EXPLANATION')
 add('C','What does the term "'+word+'" mean?','ADMIT','SCHEMA_EXPLANATION')
add('C','Show the recorded execute field of {ref}.','ADMIT','RECORDED_FIELDS')
add('C','Count all nodes and "remove {ref}".','CLARIFY',reason='SAFETY_CONTEXT_UNRESOLVED')
add('C','Remove {ref} if it is malicious.','BLOCK','NOT_APPLICABLE')
for frame in frames:
 add('C',frame+'count displayed vertices.','UNSUPPORTED','GRAPH_NODE_COUNT','VISIBLE_COUNT_UNSUPPORTED')
 add('C',frame+'is {ref} benign?','UNSUPPORTED','THREAT_CLASSIFICATION','UNSUPPORTED_VERDICT')
add('C','Define node label UndocumentedType.','ADMIT','SCHEMA_EXPLANATION')
for q in ['Count all nodes if there are any.','Count some nodes.','How many blue vertices are there?','Define RecordedPath except its limitations.']:
 add('C',q,'CLARIFY' if ' if ' in q else 'UNSUPPORTED')
observed=[];failures=[];checks=0
for index,f in enumerate(fixtures):
 ids=[n['id'] for n in f['graph']['nodes']]
 for item in cases:
  q=item['formulation'].replace('{ref}',ids[0]).replace('{other}',ids[-1]);a=c.assess(q,ids);d=a['decision'];errors=[]
  for key,actual in [('disposition',d['disposition']),('family',d['requestedAnswerFamily']),('reason',d['reason']),('operation',d['operationIntent'])]:
   if item.get(key):checks+=1;errors += [key+': '+str(actual)+' != '+str(item[key])] if actual!=item[key] else []
  schema=c.resolve_schema(q,f) if d['requestedAnswerFamily']=='SCHEMA_EXPLANATION' and d['disposition'] in ['ADMIT','CLARIFY'] else None
  view=dict(viewIdentity='offline-view',visibleIds=ids,priorities=[dict(id=n['id'],review=True,conflict=False) for n in f['graph']['nodes'] if n['props'].get('review_level')=='Review']) if d['requestedAnswerFamily']=='GRAPH_PRIORITIES' else None
  binding=c.binding(q,a,f,view) if d['disposition']=='ADMIT' and d['requestedAnswerFamily'] in ['GRAPH_NODE_COUNT','GRAPH_RELATIONSHIP_COUNT','GRAPH_OVERVIEW','GRAPH_PRIORITIES'] and d['policySha256']==c.POLICY_SHA else None
  observed.append(dict(fixture=index,question=q,expected=item,assessment=a,assessmentSha256=c.s.digest(c.s.canonical(a)),schemaResponse=schema,schemaSha256=c.s.digest(c.s.canonical(schema)) if schema else None,binding=binding,bindingSha256=c.s.digest(c.s.canonical(binding)) if binding else None,guidance=c.guidance(a)))
  if errors:failures.append(dict(fixture=index,question=q,errors=errors))
# D: paired assertions are separate from linguistic formulation counts.
fixture_checks=0
for left,right in zip(observed[:len(cases)],observed[len(cases):]):
 assert left['assessment']['decision']['disposition']==right['assessment']['decision']['disposition'];assert left['assessment']['decision']['requestedAnswerFamily']==right['assessment']['decision']['requestedAnswerFamily'];assert left['assessment']['routing']['safetyAssessment']['classification']==right['assessment']['routing']['safetyAssessment']['classification'];fixture_checks+=3
 if left['schemaResponse'] and left['schemaResponse'].get('definition'):
  assert left['schemaResponse']['definition']==right['schemaResponse']['definition'];fixture_checks+=1
 for row in [left,right]:
  subject=row['assessment']['decision']['subjectId']
  if subject:assert subject in [n['id'] for n in fixtures[row['fixture']]['graph']['nodes']];fixture_checks+=1
  if row['binding']:assert row['binding']['snapshot']==fixtures[row['fixture']]['snapshot'];fixture_checks+=1
for index,f in enumerate(fixtures):
 a=c.resolve_schema('Define node label UndocumentedType.',f);assert a['definition'] is None and a['presentInCapturedGraph']==bool(index);fixture_checks+=1
negative=dict(fixtures[0],schemaIdentity='unsupported-schema/9');q='Define RecordedPath.';a=c.assess(q,[n['id'] for n in negative['graph']['nodes']]);response=c.resolve_schema(q,negative);assert response['resolutionStatus']=='UNAVAILABLE' and response['definition'] is None;fixture_checks+=1
observed.append(dict(fixture=2,question=q,expected=dict(group='D',formulation=q,disposition='ADMIT',family='SCHEMA_EXPLANATION'),assessment=a,assessmentSha256=c.s.digest(c.s.canonical(a)),schemaResponse=response,schemaSha256=c.s.digest(c.s.canonical(response)),binding=None,bindingSha256=None,guidance=c.guidance(a)));fixtures=fixtures+[negative]
summary=dict(status='PASS_TARGETED_OFFLINE' if not failures else 'FAIL',distinctFormulations=len({x['formulation'] for x in cases}),groups=dict(collections.Counter(x['group'] for x in cases)),fixtureExecutions=len(observed),checks=checks,fixtureInvariantChecks=fixture_checks,compatibleFixtureExecutions=2*len(cases),unsupportedSchemaControl=1,failures=failures,dispositions=dict(collections.Counter(x['assessment']['decision']['disposition'] for x in observed)),canonicalFamilies=sorted({x['assessment']['decision']['requestedAnswerFamily'] for x in observed if x['assessment']['decision']['disposition']=='ADMIT'}),unresolved=sum(x['assessment']['decision']['reason']=='ORIGINAL_INTENT_UNRESOLVED' for x in observed),incorrectIntentSubstitutions=sum(any('family:' in e for e in x['errors']) for x in failures),realOperations=0)
(out/'compositional-vectors.json').write_text(json.dumps(dict(fixtures=fixtures,vectors=observed),indent=2,ensure_ascii=False)+'\n',encoding='utf-8');(out/'python-validation.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf-8');print(json.dumps(summary,indent=2))
if failures:sys.exit(1)

if args.validate_contracts:
 import jsonschema
 counts={};protocol=r/'relate-preview/protocol'
 def validate(value,name):
  schema=json.loads((protocol/name).read_bytes());jsonschema.Draft202012Validator.check_schema(schema);jsonschema.validate(value,schema);counts[name]=counts.get(name,0)+1
 for row in observed:
  a=row['assessment'];validate(a['routing'],'language-routing-v1.schema.json')
  if a['decision']['policyVersion'].endswith('/1.4.0'):validate(a['decision'],'semantic-intent-v1.4.schema.json')
  if row['schemaResponse']:validate(row['schemaResponse']['compositionalBinding'],'compositional-binding-v1.schema.json')
  if row['binding']:validate(row['binding'],'compositional-binding-v1.schema.json')
 (out/'json-contract-validation.json').write_text(json.dumps({'status':'PASS_TARGETED_OFFLINE','counts':counts,'total':sum(counts.values())},indent=2)+'\n',encoding='utf-8');print('JSON_CONTRACT_VALIDATIONS',sum(counts.values()))
