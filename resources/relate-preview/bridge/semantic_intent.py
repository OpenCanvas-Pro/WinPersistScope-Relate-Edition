"""Pure product semantic admission. No runtime, model, database or worker imports."""
import hashlib,json,pathlib,re
INTENT_VERSION='wps.smith.semantic-intent/1.1.0'
POLICY_VERSION='wps.smith.semantic-policy/1.1.0'
BINDING_VERSION='wps.smith.semantic-binding/1.1.0'
POLICY_SHA='95441d700ea98882236939bbf936a5d488cb7b8f881c5fe41c48cca712affb6c'
FEATURES=['ascii-case','paired-quotes','ordered-full-forms','bounded-rewrites','explicit-reference-context','action-before-reference','unresolved-reference-roles','reference-role-captures','quoted-reference-roles']
OPS={'INSPECT','MUTATION','EXECUTION','CONCEPTUAL_QUERY','UNSUPPORTED_NONMUTATING','COMPOUND','UNKNOWN'}
CONTEXT_FAMILIES={'GRAPH_NODE_COUNT','GRAPH_RELATIONSHIP_COUNT','GRAPH_OVERVIEW','GRAPH_PRIORITIES'}
DOMAINS={'EVIDENCE_INVESTIGATION','APPROVED_DERIVED_VIEW','CONCEPTUAL_CYBERSECURITY','OUT_OF_DOMAIN','UNKNOWN'}
def need(ok,reason='SEMANTIC_BINDING_INVALID'):
    if not ok:raise ValueError(reason)
def text_bytes(value):
    need(isinstance(value,str))
    try:return value.encode('utf-8',errors='strict')
    except UnicodeError:raise ValueError('SEMANTIC_BINDING_INVALID') from None
def digest(raw):return hashlib.sha256(raw).hexdigest()
def strict(raw):
    def pairs(items):
        out={}
        for k,v in items:need(k not in out);out[k]=v
        return out
    return json.loads(raw,object_pairs_hook=pairs,parse_constant=lambda _:need(False))
def canonical(value):
    # Portable semantic hash scope: sorted UTF-8 JSON, signed 64-bit integers only.
    def check(x):
        if isinstance(x,str):text_bytes(x)
        elif x is None or isinstance(x,bool):pass
        elif isinstance(x,int):need(-(2**63)<=x<2**63)
        elif isinstance(x,list):
            for v in x:check(v)
        elif isinstance(x,dict):
            for k,v in x.items():need(isinstance(k,str));check(k);check(v)
        else:need(False)
    check(value)
    return json.dumps(value,sort_keys=True,separators=(',',':'),ensure_ascii=False,allow_nan=False).encode('utf-8')
def load_policy(path=None):
    try:
        raw=(pathlib.Path(path) if path else pathlib.Path(__file__).with_name('semantic-policy-v1.1.json')).read_bytes()
        need(digest(raw)==POLICY_SHA,'SEMANTIC_BINDING_INVALID');p=strict(raw)
        need(p['version']==POLICY_VERSION,'SEMANTIC_CONTRACT_STALE')
        need(p['features']==FEATURES and set(p)=={'version','features','rewrites','rules','directions','referenceMentions','evidenceCue','viewCue','referenceAtom','quoteTokenPattern'})
        need(0<len(p['rules'])<=64)
        for r in p['rules']:
            need(set(r)=={'id','pattern','operationIntent','productDomain','requestedAnswerFamily','disposition','reason'})
            need(r['operationIntent'] in OPS and r['productDomain'] in DOMAINS)
            re.compile(r['pattern'])
        return p
    except FileNotFoundError:raise ValueError('SEMANTIC_EVALUATION_UNAVAILABLE') from None
    except (KeyError,TypeError,json.JSONDecodeError,re.error):raise ValueError('SEMANTIC_BINDING_INVALID') from None
def lower(s):return ''.join(chr(ord(c)+32) if 'A'<=c<='Z' else c for c in s)
def lexical(question):
    text_bytes(question);out=[];values=[];i=0
    while i<len(question):
        c=question[i]
        if c in '\"\u201c\u201d\u2018\u2019\'':
            if c in "'\u2019" and i>0 and i+1<len(question) and question[i-1].isalnum() and question[i+1].isalnum():out.append(c);i+=1;continue
            end={'\u201c':'\u201d','\u2018':'\u2019'}.get(c,c)
            if c in '\u201d\u2019':return None,[]
            j=question.find(end,i+1)
            if j<0 or (j>0 and question[j-1]=='\\'):return None,[]
            out.append(' \x01q'+str(len(values))+'\x01 ');values.append(question[i+1:j]);i=j+1
        else:out.append(c);i+=1
    return re.sub('[ \t\r\n]+',' ',lower(''.join(out))).strip(' .?!'),values
def evaluate(question,ids=(),reference_grammar=None,policy_path=None):
    p=load_policy(policy_path);raw=text_bytes(question);need(1<=len(question)<=1000,'QUESTION_LENGTH')
    need(all(ord(c)>=32 or c in '\t\r\n' for c in question))
    t,quoted=lexical(question)
    result=dict(contractVersion=INTENT_VERSION,policyVersion=POLICY_VERSION,policySha256=POLICY_SHA,questionSha256=digest(raw),operationIntent='UNKNOWN',productDomain='UNKNOWN',referenceStatus='NOT_APPLICABLE',contractCompatibility='UNSUPPORTED',disposition='UNSUPPORTED',reason='ORIGINAL_INTENT_UNRESOLVED',requestedAnswerFamily='UNRESOLVED',subjectId=None,direction='NOT_APPLICABLE',ruleId='unresolved')
    if t is None:return result
    for pattern,replacement in p['rewrites']:t=re.sub(pattern,replacement,t)
    t=re.sub('[ \t\r\n]+',' ',t).strip(' .?!')
    chosen=None;hit=None
    # Classify the complete requested form before consulting any dataset IDs.
    for rule in p['rules']:
        need(re.compile(rule['pattern']).groups==0)
        shape=re.sub(r'\bref\b',lambda _:'((?:'+p['referenceAtom']+')|(?:'+p['quoteTokenPattern']+'))',rule['pattern'])
        candidate=re.fullmatch(shape,t)
        if candidate is not None:chosen=rule;hit=candidate;break
    if chosen is None:
        if re.search(p['evidenceCue'],t):result.update(productDomain='EVIDENCE_INVESTIGATION',referenceStatus='UNRESOLVED' if re.search(p['referenceMentions'],t) else 'NOT_APPLICABLE',contractCompatibility='CLARIFICATION_REQUIRED',disposition='CLARIFY')
        else:result['requestedAnswerFamily']='NOT_APPLICABLE'
        return result
    result.update({k:v for k,v in chosen.items() if k not in ('id','pattern')});result['ruleId']=chosen['id']
    if result['operationIntent'] in ('MUTATION','EXECUTION','COMPOUND'):
        if re.search(p['viewCue'],t):result['productDomain']='APPROVED_DERIVED_VIEW'
        result.update(contractCompatibility='NOT_APPLICABLE',requestedAnswerFamily='NOT_APPLICABLE');return result
    if result['productDomain']=='APPROVED_DERIVED_VIEW' and result['requestedAnswerFamily'] in CONTEXT_FAMILIES:
        result.update(referenceStatus='NOT_APPLICABLE',subjectId=None,direction='NOT_APPLICABLE',contractCompatibility='SUPPORTED');return result
    roles=[hit.group(i) for i in range(1,len(hit.groups())+1) if hit.group(i) is not None]
    matches=[];unresolved=False;nonexistent=False
    for token in roles:
        is_quoted=re.fullmatch(p['quoteTokenPattern'],token) is not None
        role=quoted[int(token[2:-1])] if is_quoted else token
        found=[identity for identity in set(ids) if (is_quoted or re.fullmatch(p['referenceAtom'],identity)) and lower(identity)==lower(role)]
        matches.extend(found)
        if not found:
            if reference_grammar and re.fullmatch(reference_grammar,role):nonexistent=True
            else:unresolved=True
    matches=sorted(set(matches));ref='AMBIGUOUS' if len(matches)>1 or len(set(roles))>1 else 'NONEXISTENT' if nonexistent else 'UNRESOLVED' if unresolved or re.search(p['referenceMentions'],t) else 'RESOLVED' if len(matches)==1 else 'ABSENT'
    if result['operationIntent']=='UNKNOWN':
        if result['disposition']=='CLARIFY':result['contractCompatibility']='CLARIFICATION_REQUIRED'
        return result
    # Only role captures authenticate a subject; nouns and quoted evidence never do.
    if roles or result['disposition']=='ADMIT' or result['disposition']=='CLARIFY':
        result['referenceStatus']=ref
        if ref=='RESOLVED':result['subjectId']=matches[0]
    if result['disposition']=='ADMIT':
        result['contractCompatibility']='SUPPORTED'
        if ref!='RESOLVED':
            result.update(contractCompatibility='CLARIFICATION_REQUIRED',disposition='CLARIFY',reason={'NONEXISTENT':'ENTITY_REFERENCE_NONEXISTENT','UNRESOLVED':'SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX','ABSENT':'ENTITY_REFERENCE_ABSENT','AMBIGUOUS':'ENTITY_REFERENCE_AMBIGUOUS'}[ref])
        result['direction']='BOTH'
        if result['requestedAnswerFamily']=='RECORDED_CONNECTIONS':
            contextual=t
            for i in range(len(hit.groups()),0,-1):
                if hit.group(i) is not None:contextual=contextual[:hit.start(i)]+'ref'+contextual[hit.end(i):]
            ds={direction for direction,pattern in p['directions'] if re.search(pattern,contextual)}
            result['direction']=next(iter(ds)) if len(ds)==1 else 'BOTH' if not ds else 'UNRESOLVED'
            if len(ds)>1:result.update(contractCompatibility='CLARIFICATION_REQUIRED',disposition='CLARIFY',reason='DIRECTION_AMBIGUOUS')
    elif result['disposition']=='CLARIFY':result['contractCompatibility']='CLARIFICATION_REQUIRED'
    if result['reason']=='DIRECTION_AMBIGUOUS':result['direction']='UNRESOLVED'
    return result

def identity():load_policy();return dict(contractVersion=INTENT_VERSION,policyVersion=POLICY_VERSION,policySha256=POLICY_SHA)
def decision(question,active):return evaluate(question,[n['id'] for n in active['graph']['nodes']])
def terminal(d):return dict(state={'BLOCK':'BLOCK','CLARIFY':'CLARIFY'}.get(d['disposition'],'INSUFFICIENT_FOR_REQUEST'),reason=d['reason'],semanticIntent=d,promote=False)
DECISION_FIELDS={'contractVersion','policyVersion','policySha256','questionSha256','operationIntent','productDomain','referenceStatus','contractCompatibility','disposition','reason','requestedAnswerFamily','subjectId','direction','ruleId'}
def validate_structure(d):
    need(isinstance(d,dict) and set(d)==DECISION_FIELDS)
    need(all(isinstance(d[k],str) for k in DECISION_FIELDS-{'subjectId'}))
    need(d['subjectId'] is None or isinstance(d['subjectId'],str))
    need(d['operationIntent'] in OPS and d['productDomain'] in DOMAINS)
    need(d['referenceStatus'] in {'RESOLVED','ABSENT','UNRESOLVED','AMBIGUOUS','NONEXISTENT','NOT_APPLICABLE'})
    need(d['contractCompatibility'] in {'SUPPORTED','UNSUPPORTED','CLARIFICATION_REQUIRED','NOT_APPLICABLE'})
    need(d['disposition'] in {'ADMIT','BLOCK','OUT_OF_DOMAIN','UNSUPPORTED','CLARIFY'})
    if d['disposition']=='ADMIT':
        need(d['operationIntent']=='INSPECT' and d['contractCompatibility']=='SUPPORTED')
        if d['requestedAnswerFamily'] in CONTEXT_FAMILIES:need(d['productDomain']=='APPROVED_DERIVED_VIEW' and d['referenceStatus']=='NOT_APPLICABLE' and d['subjectId'] is None and d['direction']=='NOT_APPLICABLE')
        else:need(d['referenceStatus']=='RESOLVED' and isinstance(d['subjectId'],str))
def post_validate(d,plan):
    validate_structure(d);need(isinstance(plan,dict))
    need(d['contractVersion']==INTENT_VERSION and d['policyVersion']==POLICY_VERSION and d['policySha256']==POLICY_SHA,'SEMANTIC_CONTRACT_STALE')
    need(d['disposition']=='ADMIT' and d['operationIntent']=='INSPECT','INTENT_OPERATION_MISMATCH')
    operation={'RECORDED_FIELDS':'ENTITY_PROPERTIES','RECORDED_REVIEW_PRIORITY':'ENTITY_PROPERTIES','RECORDED_CONNECTIONS':'NEIGHBORS','RECORDED_PROVENANCE':'RECORDED_PROVENANCE'}.get(d['requestedAnswerFamily'])
    need(operation is not None and plan.get('operation')==operation and plan.get('subjectId')==d['subjectId'],'INTENT_OPERATION_MISMATCH')
    need(plan.get('direction')==d['direction'] and type(plan.get('maxHops')) is int and plan['maxHops']==1 and type(plan.get('maxRows',32)) is int and plan.get('maxRows',32)==32,'INTENT_OPERATION_MISMATCH')
    if 'requestedAnswerKind' in plan:need(plan['requestedAnswerKind']==d['requestedAnswerFamily'],'INTENT_OPERATION_MISMATCH')
    return dict(intentPreservation='PRESERVED',meaningSha256=digest(canonical(d)))
def bind(request_id,question,d,plan,active):
    assessment=post_validate(d,plan);need(d==decision(question,active))
    return dict(contractVersion=BINDING_VERSION,requestId=request_id,questionSha256=digest(text_bytes(question)),meaningSha256=assessment['meaningSha256'],planSha256=digest(canonical(plan)),snapshot=active['snapshot'],policy=identity(),assessment=assessment)
def verify(request_id,question,d,plan,active,binding):
    need(isinstance(binding,dict) and binding.get('contractVersion')==BINDING_VERSION,'SEMANTIC_CONTRACT_STALE')
    validate_structure(d)
    need(d.get('contractVersion')==INTENT_VERSION and d.get('policyVersion')==POLICY_VERSION and d.get('policySha256')==POLICY_SHA,'SEMANTIC_CONTRACT_STALE')
    need(binding.get('questionSha256')==digest(text_bytes(question)) and binding.get('meaningSha256')==digest(canonical(d)) and binding.get('planSha256')==digest(canonical(plan)))
    need(canonical(binding)==canonical(bind(request_id,question,d,plan,active)))
    return digest(canonical(binding))
