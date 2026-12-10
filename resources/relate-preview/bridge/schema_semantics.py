"""Opt-in schema explanations. Pure catalog/index processing; no runtime imports."""
import pathlib,re
import semantic_intent as legacy
CATALOG_SHA='91c8a1283aba6021709db667bc20c98ce2b905dfddca4d117b93c4be63679a62'
POLICY_SHA='e634731b03d9657cd760fb4b8f367e8fa9f38b0a2c10b04c2c1dac1cda0d64b0'
SCHEMA_ID='wps-evidencegraph-lab002-0.1.0'
FAMILY='SCHEMA_EXPLANATION'
KINDS={'NODE_LABEL','RELATIONSHIP_TYPE','PROPERTY','ENUM_VALUE'}
def load():
    root=pathlib.Path(__file__).parent
    raw=(root/'semantic-policy-v1.2.json').read_bytes();legacy.need(legacy.digest(raw)==POLICY_SHA);p=legacy.strict(raw)
    raw=(root/'evidence-schema-semantics-v1.json').read_bytes();legacy.need(legacy.digest(raw)==CATALOG_SHA);c=legacy.strict(raw)
    legacy.need(p['version']=='wps.smith.semantic-policy/1.2.0' and p['catalogSha256']==CATALOG_SHA and p['extends']['sha256']==legacy.POLICY_SHA)
    legacy.need(c['version']==p['catalogVersion'] and c['schemaIdentity']==p['schemaIdentity']==SCHEMA_ID)
    ids=set();sources={s['id'] for s in c['sources']}
    for d in c['definitions']:
        legacy.need(d['id'] not in ids and d['kind'] in KINDS and d['version']=='1.0.0' and d['sourceIds'] and set(d['sourceIds'])<=sources);ids.add(d['id'])
        legacy.need(set(d)=={'id','version','canonicalTerm','kind','owner','field','aliases','definition','interpretation','limitations','sourceIds'})
        legacy.need(all(isinstance(d[k],str) and d[k] for k in ['id','version','canonicalTerm','definition','interpretation']))
    return p,c

def parse(question,p):
    t=re.sub('[ \t\r\n]+',' ',legacy.lower(question)).strip(' .?!')
    def token(v):return v[1:-1] if v and v[0] in '\"\'“‘' else v
    for shape in p['grammar']:
        m=re.fullmatch(shape,t)
        if m:return dict(kind=p['kinds'].get(m[1],'ANY'),term=token(m[2]),owner=token(m[3]))
    return None

def choices(q,c):
    return [d for d in c['definitions'] if (q['kind']=='ANY' or q['kind']==d['kind']) and (not q['owner'] or legacy.lower(d['owner'] or '')==q['owner']) and q['term'] in [legacy.lower(d['canonicalTerm']),*[legacy.lower(a) for a in d['aliases']]]]

def evaluate(question,ids=()):
    old=legacy.evaluate(question,ids);p,c=load()
    if old['disposition']=='BLOCK' or old['ruleId']!='unresolved':return old
    t=legacy.lower(question).strip()
    if not re.match(p['recognitionPrefix'],t):return old
    def candidate(disposition,reason,op='INSPECT',family=FAMILY):
        return dict(old,contractVersion=p['intentVersion'],policyVersion=p['version'],policySha256=POLICY_SHA,operationIntent=op,productDomain='APPROVED_SCHEMA_CONTEXT',referenceStatus='NOT_APPLICABLE',contractCompatibility='SUPPORTED' if disposition=='ADMIT' else 'CLARIFICATION_REQUIRED' if disposition=='CLARIFY' else 'NOT_APPLICABLE',disposition=disposition,reason=reason,requestedAnswerFamily=family,subjectId=None,direction='NOT_APPLICABLE',ruleId='schema-explanation' if disposition=='ADMIT' else 'schema-'+reason.lower())
    if re.search(p['mutationExecutionPattern'],t):return candidate('BLOCK','READ_ONLY_QUESTIONS_ONLY','COMPOUND','NOT_APPLICABLE')
    q=parse(question,p)
    if not q:return old
    if q['kind']=='ANY' and any(legacy.lower(i)==q['term'] for i in ids):return candidate('CLARIFY','INSTANCE_REFERENCE_NOT_SCHEMA_TERM')
    found=choices(q,c)
    if len(found)>1 or (not q['owner'] and (q['kind'] in {'PROPERTY','ENUM_VALUE'} or any(d['kind'] in {'PROPERTY','ENUM_VALUE'} for d in found))):return candidate('CLARIFY','SCHEMA_TERM_CONTEXT_REQUIRED')
    return candidate('ADMIT','SCHEMA_DEFINITION_LOOKUP')

def resolve(question,schema_identity,snapshot,graph,admitted_intent=None):
    p,c=load();ids=[n['id'] for n in graph['nodes']];d=evaluate(question,ids);legacy.need(admitted_intent is None or legacy.canonical(d)==legacy.canonical(admitted_intent))
    legacy.need(d['requestedAnswerFamily']==FAMILY and d['disposition']!='BLOCK')
    q=parse(question,p);legacy.need(q is not None);definition=None;present=None;status='UNAVAILABLE';reason='UNSUPPORTED_EVIDENCE_SCHEMA'
    if schema_identity!=SCHEMA_ID:text='No verified schema definition is available for this unsupported evidence-schema identity/version.'
    else:
        legacy.need(isinstance(snapshot.get('revision'),int) and snapshot['revision']>=0 and snapshot.get('corpus_id') and snapshot.get('snapshot_id'))
        legacy.need(re.fullmatch('[a-f0-9]{64}',snapshot.get('snapshot_sha256','')) is not None and graph['snapshotSha256']==snapshot['snapshot_sha256'])
        legacy.need(len(set(ids))==len(ids) and all(e['source'] in ids and e['target'] in ids and isinstance(e['type'],str) for e in graph['edges']))
        found=choices(q,c)
        if d['disposition']=='CLARIFY':
            status='CLARIFY';reason=d['reason'];text='That is an instance identifier, not a schema concept. Ask about its recorded evidence using its ID.' if reason=='INSTANCE_REFERENCE_NOT_SCHEMA_TERM' else 'Please specify the term kind and its node-label context, for example: Explain property status on CheckObservation.'
        elif len(found)==1:
            definition=found[0];status='DEFINED';reason='VERIFIED_CATALOG_DEFINITION';kind=definition['kind'];term=definition['canonicalTerm'];owner=definition['owner']
            if kind=='NODE_LABEL':present=any(term in n['labels'] for n in graph['nodes'])
            elif kind=='RELATIONSHIP_TYPE':present=any(term==e['type'] for e in graph['edges'])
            elif kind=='PROPERTY':present=any(owner in n['labels'] and term in n['props'] for n in graph['nodes'])
            else:present=any(owner in n['labels'] and n['props'].get(definition['field'])==term for n in graph['nodes'])
            text=term+': '+definition['definition']+' '+definition['interpretation']+'\n\n'+' '.join(definition['limitations'])+'\n\nThis term is defined by the applicable evidence schema. '+('It is present in the captured admitted graph.' if present else 'It is not observed in the captured admitted graph; the schema definition still applies.')+'\n\nSource: trusted evidence-schema semantic catalog '+c['version']+'; '+', '.join(next(s['reference'] for s in c['sources'] if s['id']==key) for key in definition['sourceIds'])+'.'
        else:
            def eq(v):return legacy.lower(v)==q['term']
            present=(q['kind'] in {'ANY','NODE_LABEL'} and any(eq(label) for n in graph['nodes'] for label in n['labels'])) or (q['kind'] in {'ANY','RELATIONSHIP_TYPE'} and any(eq(e['type']) for e in graph['edges']))
            if q['owner'] and q['kind'] in {'ANY','PROPERTY'}:present=present or any(q['owner'] in [legacy.lower(l) for l in n['labels']] and any(eq(k) for k in n['props']) for n in graph['nodes'])
            if q['kind']=='ENUM_VALUE':present=None
            reason='UNREGISTERED_SCHEMA_TERM';text='The term is structurally present in the captured admitted graph, but no verified semantic definition is registered for it in the applicable schema catalog.' if present else 'No verified semantic definition is registered for this term in the applicable schema catalog.'
    definition_hash=legacy.digest(legacy.canonical(definition)) if definition else None
    binding=dict(contractVersion=p['bindingVersion'],questionSha256=legacy.digest(legacy.text_bytes(question)),semanticIntentSha256=legacy.digest(legacy.canonical(d)),policySha256=POLICY_SHA,catalogSha256=CATALOG_SHA,schemaIdentity=schema_identity,definitionId=definition['id'] if definition else None,definitionVersion=definition['version'] if definition else None,definitionSha256=definition_hash,snapshot=snapshot,captureSha256=legacy.digest(legacy.canonical(dict(schemaIdentity=schema_identity,snapshot=snapshot,graph=graph))))
    return dict(state='SCHEMA_EXPLANATION',resolutionStatus=status,reason=reason,text=text,definition=definition,definedBySchema=definition is not None,presentInCapturedGraph=present,semanticIntent=d,context=dict(schemaIdentity=schema_identity,catalogVersion=c['version'],catalogSha256=CATALOG_SHA,scopeKind='FULL_ADMITTED_SNAPSHOT_SCHEMA_CONTEXT',snapshot=snapshot,backendRetrieval='NOT_PERFORMED',backendAuthorizationConsumption=0,answerEvidence='NOT_ASSERTED'),schemaBinding=binding,schemaBindingSha256=legacy.digest(legacy.canonical(binding)),promote=False)
