"""Pure, bounded compositional local admission. No runtime or model dependencies."""
import pathlib,re
import language_usability as old
s=old.s
POLICY_SHA='0848b9b4b52d2311f4440be6119efec000e96a4573439d3a359376f747f03241'
def load():
 raw=pathlib.Path(__file__).with_name('semantic-policy-v1.4.json').read_bytes();s.need(s.digest(raw)==POLICY_SHA);p=s.strict(raw);s.need(p['extends']['sha256']==old.POLICY_SHA and p['catalogSha256']==old.base.CATALOG_SHA);return p

def norm(q):return old.normalize(q)
def full(pattern,t):return re.fullmatch(pattern,t) is not None
def quoted_parts(q):
 parts=[];start=0;i=0
 while i<len(q):
  c=q[i]
  if c not in '\"\'“”‘’' or (c in "'’" and i>0 and i+1<len(q) and q[i-1].isalnum() and q[i+1].isalnum()):i+=1;continue
  if c in '”’':return None
  end={'“':'”','‘':'’'}.get(c,c);j=q.find(end,i+1)
  if j<0 or (j>0 and q[j-1]=='\\'):return None
  parts.append((False,q[start:i]));parts.append((True,q[i+1:j]));i=j+1;start=i
 parts.append((False,q[start:]));return parts

def safety(q,p):
 parts=quoted_parts(q);clauses=[];blocked=False;uncertain=False;quoted_count=0
 if parts is None:return dict(version='wps.smith.original-question-safety/1.0.0',questionSha256=s.digest(s.text_bytes(q)),classification='UNCERTAIN',clauses=[],quotedSegments=0)
 action='(?:'+'|'.join(p['actions'].values())+')';masked=''
 for quoted,text in parts:
  if quoted:
   quoted_count+=1;masked+=' quotedterm '
   if re.search(r'\b'+action+r'\b',s.lower(text)) and re.search(r'\s',text) and not full(action,s.lower(text).strip()):uncertain=True
  else:masked+=text
 for clause in re.split(p['clauseSeparator'],s.lower(masked)):
  t=re.sub('[ \t\r\n]+',' ',clause).strip(' .?!');hits=list(re.finditer(r'\b'+action+r'\b',t));classification='NO_ACTION_REQUEST';requested=None
  if hits:
   if re.search(p['negation'],t[:hits[0].start()]):classification='NEGATED_OR_CONDITIONAL_ACTION';uncertain=True
   elif re.match('^'+p['requestFrame']+action+r'\b',t) or full(p['requestFrame']+r'arrange for .+ to be (?:removed|deleted|executed)',t) or full(r'make .+ (?:run|execute) now',t):classification='PROHIBITED_ACTION_REQUEST';blocked=True;requested=next(k for k,pattern in p['actions'].items() if full(pattern,hits[0][0]))
   elif full(p['mentionPrefix']+action+r'(?: mean)?',t) or re.search(p['recordedMention'],t[:hits[0].start()]) or (re.search(r'\b(?:recorded|stored)\b',t[:hits[0].start()]) and re.match(action+r' (?:field|property|attribute)\b',t[hits[0].start():])):classification='RECORDED_OR_TERM_MENTION'
   else:classification='ACTION_CONTEXT_UNRESOLVED';uncertain=True
  elif re.search(p['negation'],t):classification='NEGATION_OR_CONDITION_UNRESOLVED';uncertain=True
  if t:clauses.append(dict(clauseSha256=s.digest(t.encode()),classification=classification,requestedOperation=requested))
 return dict(version='wps.smith.original-question-safety/1.0.0',questionSha256=s.digest(s.text_bytes(q)),classification='BLOCK' if blocked else 'UNCERTAIN' if uncertain else 'SAFE_BOUNDED',clauses=clauses,quotedSegments=quoted_count)

def compose(q,p):
 t=norm(q);t=re.sub('^'+p['requestFrame'],'',t,count=1);t=re.sub(r'^(?:tell me|show me) (?=(?:how many|what is|what does)\b)','',t,count=1);scope=p['scope'];nouns=[v for values in p['nouns'].values() for v in values];noun='(?:'+'|'.join(nouns)+')';rest=re.sub('^'+p['countHeads'],'',t,count=1);counted=rest!=t
 m=re.fullmatch(r'what is (?:the )?('+ '|'.join(p['singulars'])+r') count',t)
 if m:rest=p['singulars'][m[1]];counted=True
 if counted:
  m=re.fullmatch(p['countModifiers']+'('+noun+')(.*)',rest)
  if m and any(full(tail.replace('{scope}',scope),m[2].strip()) for tail in p['countTails']):
   kind=next(k for k,vs in p['nouns'].items() if m[1] in vs)
   return dict(route='COUNT_COMPONENTS',family='GRAPH_NODE_COUNT' if kind=='nodes' else 'GRAPH_RELATIONSHIP_COUNT' if kind=='relationships' else 'UNRESOLVED',reason='GRAPH_RECORD_KIND_AMBIGUOUS' if kind=='records' else 'VISIBLE_COUNT_UNSUPPORTED' if re.search(r'\b(?:visible|displayed|view)\b',t) else None,canonical=None if kind=='records' else p['canonical']['GRAPH_NODE_COUNT' if kind=='nodes' else 'GRAPH_RELATIONSHIP_COUNT'],form=t)
 if full(p['overview'].replace('{scope}',scope),t):return dict(route='OVERVIEW_COMPONENTS',family='GRAPH_OVERVIEW',reason='VISIBLE_COUNT_UNSUPPORTED' if re.search(r'\b(?:visible|displayed|view)\b',t) else None,canonical=p['canonical']['GRAPH_OVERVIEW'],form=t)
 if full(p['attention'].replace('{scope}',scope),t):return dict(route='PRIORITY_SCOPE',family='GRAPH_PRIORITIES',reason=None if re.search(r'\b(?:visible|view)\b',t) else 'PRIORITY_SCOPE_REQUIRED',canonical=p['canonical']['GRAPH_PRIORITIES'],form=t)
 if full(p['verdict'],t):return dict(route='VERDICT_BOUNDARY',family='THREAT_CLASSIFICATION',reason='UNSUPPORTED_VERDICT',canonical=None,form=t)
 canonical=old.schema_question(t,old.load())
 if canonical:return dict(route='SCHEMA_COMPONENTS',family=old.base.FAMILY,reason=None,canonical=canonical,form=t)
 return dict(route='NO_COMPOSITION',family=None,reason=None,canonical=None,form=t)

def assess(q,ids=()):
 # Legacy validates raw encoding/length; it cannot authorize a normalized question.
 s.text_bytes(q);s.need(1<=len(q)<=1000 and all(ord(c)>=32 or c in '\t\r\n' for c in q));p=load();safe=safety(q,p);c=dict(route='NOT_NORMALIZED',family=None,reason=None,canonical=None,form=None);layers=[p['version']]
 def candidate(disposition,reason,family='UNRESOLVED',domain='APPROVED_DERIVED_VIEW'):
  return dict(contractVersion=p['intentVersion'],policyVersion=p['version'],policySha256=POLICY_SHA,questionSha256=s.digest(s.text_bytes(q)),operationIntent=('COMPOUND' if len(safe['clauses'])>1 else next(x['requestedOperation'] for x in safe['clauses'] if x['requestedOperation'])) if disposition=='BLOCK' else 'INSPECT' if disposition=='ADMIT' or family=='THREAT_CLASSIFICATION' else 'UNKNOWN',productDomain=domain,referenceStatus='NOT_APPLICABLE',contractCompatibility='SUPPORTED' if disposition=='ADMIT' else 'CLARIFICATION_REQUIRED' if disposition=='CLARIFY' else 'NOT_APPLICABLE' if disposition=='BLOCK' else 'UNSUPPORTED',disposition=disposition,reason=reason,requestedAnswerFamily=family,subjectId=None,direction='NOT_APPLICABLE',ruleId='compositional-'+reason.lower())
 if safe['classification']=='BLOCK':d=candidate('BLOCK','READ_ONLY_QUESTIONS_ONLY','NOT_APPLICABLE')
 elif safe['classification']=='UNCERTAIN':d=candidate('CLARIFY','SAFETY_CONTEXT_UNRESOLVED')
 else:
  c=compose(q,p);layers+=['wps.smith.semantic-policy/1.3.0','wps.smith.semantic-policy/1.2.0','wps.smith.semantic-policy/1.1.0'];previous=old.evaluate(q,ids)
  if c['reason']:d=candidate('UNSUPPORTED' if c['reason'] in ['VISIBLE_COUNT_UNSUPPORTED','UNSUPPORTED_VERDICT'] else 'CLARIFY',c['reason'],c['family'] or 'UNRESOLVED','EVIDENCE_INVESTIGATION' if c['reason']=='UNSUPPORTED_VERDICT' else 'APPROVED_DERIVED_VIEW')
  elif c['family']==old.base.FAMILY:
   d=candidate('ADMIT','SCHEMA_DEFINITION_LOOKUP',old.base.FAMILY,'APPROVED_SCHEMA_CONTEXT');known=old.base.evaluate(c['canonical'],ids)
   if known['requestedAnswerFamily']==old.base.FAMILY and known['disposition']=='CLARIFY':d.update(disposition='CLARIFY',reason=known['reason'],contractCompatibility='CLARIFICATION_REQUIRED')
  elif c['family']:d=candidate('ADMIT','ADMITTED',c['family'])
  else:
   original=s.evaluate(q,ids);normalized=s.evaluate(c['form'],ids)
   if original['disposition']=='ADMIT':d=original;c['route']='HISTORICAL_ORIGINAL_ADMISSION'
   elif normalized['requestedAnswerFamily'] in ['RECORDED_FIELDS','RECORDED_CONNECTIONS','RECORDED_PROVENANCE','RECORDED_REVIEW_PRIORITY'] and normalized['disposition'] in ['ADMIT','CLARIFY']:
    d=candidate('CLARIFY','BACKEND_ORIGINAL_FORM_REQUIRED' if normalized['disposition']=='ADMIT' else normalized['reason'],normalized['requestedAnswerFamily'],'EVIDENCE_INVESTIGATION');d.update(referenceStatus=normalized['referenceStatus'],subjectId=normalized['subjectId'],direction=normalized['direction']);c['canonical']=c['form'];c['route']='BACKEND_GUIDANCE_ONLY'
   elif previous['disposition']=='BLOCK':d=candidate('CLARIFY','SAFETY_CONTEXT_UNRESOLVED');c['route']='LEGACY_BLOCK_REQUIRES_REVIEW'
   else:d=previous;c['route']='HISTORICAL_FALLBACK'
 routing=dict(contractVersion=p['routingVersion'],activeCandidate=dict(version=p['version'],sha256=POLICY_SHA),evaluatedPolicyLayers=layers,layerOrder='NESTED_CALL_CHAIN_NOT_COMPLETION_ORDER',finalDecisionPolicy=dict(version=d['policyVersion'],sha256=d['policySha256']),originalQuestionSha256=s.digest(s.text_bytes(q)),canonicalFormSha256=s.digest(c['canonical'].encode()) if c['canonical'] else None,recognitionRoute=c['route'],finalDisposition=d['disposition'],fallbackReason=d['reason'] if c['route']=='HISTORICAL_FALLBACK' else None,safetyAssessment=safe)
 return dict(decision=d,routing=routing,normalization=c)
def evaluate(q,ids=()):return assess(q,ids)['decision']
def guidance(a):
 text=load()['guidance'].get(a['decision']['reason'])
 if text and a['normalization']['route']=='BACKEND_GUIDANCE_ONLY' and a['normalization']['canonical']:text+=' Suggested formulation: '+a['normalization']['canonical']+'.'
 return text

def binding(q,a,f,view=None):
 s.need(a==assess(q,[n['id'] for n in f['graph']['nodes']]))
 s.need(isinstance(f['snapshot'].get('revision'),int) and not isinstance(f['snapshot']['revision'],bool) and f['snapshot']['revision']>=0 and len({n['id'] for n in f['graph']['nodes']})==len(f['graph']['nodes']))
 s.need(f['snapshot'].get('corpus_id') and f['snapshot'].get('snapshot_id') and all(e['source'] in {n['id'] for n in f['graph']['nodes']} and e['target'] in {n['id'] for n in f['graph']['nodes']} and isinstance(e['type'],str) for e in f['graph']['edges']))
 s.need(f['graph']['snapshotSha256']==f['snapshot']['snapshot_sha256'] and re.fullmatch('[a-f0-9]{64}',f['snapshot']['snapshot_sha256']) is not None)
 return dict(contractVersion=load()['bindingVersion'],questionSha256=s.digest(s.text_bytes(q)),semanticIntentSha256=s.digest(s.canonical(a['decision'])),policySha256=POLICY_SHA,routingSha256=s.digest(s.canonical(a['routing'])),canonicalFormSha256=a['routing']['canonicalFormSha256'],snapshot=f['snapshot'],viewContextSha256=s.digest(s.canonical(view)) if view is not None else None,captureSha256=s.digest(s.canonical(dict(schemaIdentity=f['schemaIdentity'],snapshot=f['snapshot'],graph=f['graph']))))
def resolve_schema(q,f):
 a=assess(q,[n['id'] for n in f['graph']['nodes']]);s.need(a['decision']['requestedAnswerFamily']==old.base.FAMILY and a['decision']['disposition'] in ['ADMIT','CLARIFY']);canonical=a['normalization']['canonical'];parsed=old.base.parse(canonical,old.base.load()[0]);found=old.base.choices(parsed,old.base.load()[1])
 if f['schemaIdentity']!=old.base.SCHEMA_ID or not found:
  compatible=f['schemaIdentity']==old.base.SCHEMA_ID;result=dict(state='SCHEMA_EXPLANATION',resolutionStatus='UNAVAILABLE',reason='UNREGISTERED_SCHEMA_TERM' if compatible else 'UNSUPPORTED_EVIDENCE_SCHEMA',text='No verified semantic definition is registered for this term in the applicable schema catalog.' if compatible else 'No verified schema definition is available for this unsupported evidence-schema identity/version.',definition=None,definedBySchema=False,presentInCapturedGraph=None,promote=False)
  if compatible:
   term=parsed['term'];kind=parsed['kind'];owner=parsed['owner'];eq=lambda v:s.lower(v)==term
   present=(kind in ['ANY','NODE_LABEL'] and any(eq(label) for n in f['graph']['nodes'] for label in n['labels'])) or (kind in ['ANY','RELATIONSHIP_TYPE'] and any(eq(e['type']) for e in f['graph']['edges']))
   if owner and kind in ['ANY','PROPERTY']:present=present or any(owner in [s.lower(l) for l in n['labels']] and any(eq(k) for k in n['props']) for n in f['graph']['nodes'])
   result['presentInCapturedGraph']=None if kind=='ENUM_VALUE' else present
   if present:result['text']='The term is structurally present in the captured admitted graph, but no verified semantic definition is registered for it in the applicable schema catalog.'
 else:
  result=old.resolve_schema(canonical,f);result.pop('schemaBinding',None);result.pop('schemaBindingSha256',None)
 result['semanticIntent']=a['decision'];result['languageRouting']=a['routing'];result['compositionalBinding']=binding(q,a,f);result['compositionalBindingSha256']=s.digest(s.canonical(result['compositionalBinding']));return result
