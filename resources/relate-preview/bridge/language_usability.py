"""Bounded English candidate. Pure local admission; no backend or LLM fallback."""
import pathlib,re
import schema_semantics as base
s=base.legacy
POLICY_SHA='198d16b6b4403424da780cb111c624f1d2a0e8e0954fdb3d28b326dd868fdea7'
VERSION='wps.smith.semantic-policy/1.3.0'
GUIDANCE={'GRAPH_RECORD_KIND_AMBIGUOUS','VISIBLE_COUNT_UNSUPPORTED','ANSWER_FAMILY_REQUIRED'}
def load():
 raw=pathlib.Path(__file__).with_name('semantic-policy-v1.3.json').read_bytes();s.need(s.digest(raw)==POLICY_SHA);p=s.strict(raw);s.need(p['extends']['sha256']==base.POLICY_SHA and p['catalogSha256']==base.CATALOG_SHA and p['version']==VERSION);return p

def normalize(q):return re.sub('[ \t\r\n]+',' ',s.lower(q)).strip(' .?!').replace("what's ",'what is ').replace('what’s ','what is ')
def schema_question(q,p):
 t=normalize(q)
 for pattern in p['schemaGrammar']:
  m=re.fullmatch(pattern,t)
  if m:return 'Explain '+((m[1]+' ') if m[1] and m[1]!='term' else '')+m[2]+((' on '+m[3]) if m[3] else '')+'.'
 return None

def graph_question(q,p):
 return next((rule['canonicalQuestion'] for rule in p['graphRules'] if re.fullmatch(rule['pattern'],normalize(q))),None)
def rebind(d,q,p,rule=None):return dict(d,contractVersion=p['intentVersion'],policyVersion=p['version'],policySha256=POLICY_SHA,questionSha256=s.digest(s.text_bytes(q)),ruleId=rule or d['ruleId'])
def evaluate(q,ids=()):
 p=load();old=base.evaluate(q,ids);t=normalize(q)
 if old['disposition']=='BLOCK':return old
 def candidate(reason,disposition='CLARIFY'):
  return rebind(dict(old,operationIntent='UNKNOWN' if disposition=='CLARIFY' else 'COMPOUND',productDomain='EVIDENCE_INVESTIGATION' if reason=='ANSWER_FAMILY_REQUIRED' else 'APPROVED_DERIVED_VIEW',referenceStatus='NOT_APPLICABLE',contractCompatibility='CLARIFICATION_REQUIRED' if disposition=='CLARIFY' else 'NOT_APPLICABLE',disposition=disposition,reason=reason,requestedAnswerFamily='UNRESOLVED' if disposition=='CLARIFY' else 'NOT_APPLICABLE',subjectId=None,direction='NOT_APPLICABLE'),q,p,'language-'+reason.lower())
 if re.match(p['prohibitionPrefix'],t) and re.search(p['prohibitionPattern'],t):return candidate('READ_ONLY_QUESTIONS_ONLY','BLOCK')
 if old['ruleId']!='unresolved':return rebind(old,q,p) if old['requestedAnswerFamily']==base.FAMILY else old
 for name,reason in [('recordsPattern','GRAPH_RECORD_KIND_AMBIGUOUS'),('visiblePattern','VISIBLE_COUNT_UNSUPPORTED'),('vaguePattern','ANSWER_FAMILY_REQUIRED')]:
  if re.fullmatch(p[name],t):return candidate(reason)
 # Normalize only local question grammar. Never rewrite a backend investigation.
 normalized=base.evaluate(t,ids)
 if normalized['ruleId']!='unresolved' and normalized['requestedAnswerFamily']!=base.FAMILY and normalized['disposition']!='ADMIT':return rebind(normalized,q,p)
 canonical=graph_question(q,p)
 if canonical:return rebind(s.evaluate(canonical,ids),q,p,'language-graph-paraphrase')
 canonical=schema_question(q,p)
 if canonical:return rebind(base.evaluate(canonical,ids),q,p)
 return old

def clarification(d):return load()['clarifications'].get(d['reason'])
def resolve_schema(q,f,d=None):
 p=load();d=evaluate(q,[n['id'] for n in f['graph']['nodes']]) if d is None else d;canonical=schema_question(q,p);s.need(canonical and d==evaluate(q,[n['id'] for n in f['graph']['nodes']]))
 a=base.resolve(canonical,f['schemaIdentity'],f['snapshot'],f['graph']);a['semanticIntent']=d
 if a['resolutionStatus']=='CLARIFY' and d['reason']=='SCHEMA_TERM_CONTEXT_REQUIRED':
  parsed=base.parse(canonical,base.load()[0]);choices=base.choices(parsed,base.load()[1]);options=[]
  for definition in choices:
   if definition['owner']:
    kind={'PROPERTY':'property','ENUM_VALUE':'enumeration value'}.get(definition['kind'])
    if kind:options.append('Explain '+kind+' '+definition['canonicalTerm']+' on '+definition['owner']+'.')
  if options:a['text']='Please specify the registered term context. Supported formulations: '+' | '.join(sorted(set(options)))
 b=a['schemaBinding'];b.update(contractVersion=p['bindingVersion'],questionSha256=s.digest(s.text_bytes(q)),semanticIntentSha256=s.digest(s.canonical(d)),policySha256=POLICY_SHA);a['schemaBindingSha256']=s.digest(s.canonical(b));return a

def graph_binding(q,d,f):
 p=load();canonical=graph_question(q,p);s.need(canonical and d==evaluate(q,[n['id'] for n in f['graph']['nodes']]))
 return dict(contractVersion=p['languageBindingVersion'],questionSha256=s.digest(s.text_bytes(q)),semanticIntentSha256=s.digest(s.canonical(d)),policySha256=POLICY_SHA,canonicalQuestionSha256=s.digest(s.text_bytes(canonical)),snapshot=f['snapshot'],captureSha256=s.digest(s.canonical(dict(snapshot=f['snapshot'],graph=f['graph'],scopeKind='FULL_SNAPSHOT_CONTEXT'))))
