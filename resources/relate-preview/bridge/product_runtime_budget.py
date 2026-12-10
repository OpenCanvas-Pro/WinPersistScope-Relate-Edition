"""Product-only runtime budget and advisory observations; no warm-up or token probe."""
import json
import urllib.request
from latency import Trace

class ProductTrace(Trace):
    def data(self):
        value=super().data();value['runtime']=getattr(self,'runtime',None);return value

def prepare_generation(question,facts,prompt_factory,options):
    prompt,system,fmt=prompt_factory(question,facts)
    # Conservative byte-based admission estimate, NOT a verified tokenizer count.
    # No tokenizer endpoint/inference is issued. Larger inputs stay deterministic.
    input_bytes=len(json.dumps(dict(messages=[{'role':'system','content':system},{'role':'user','content':json.dumps(prompt,ensure_ascii=False)}],format=fmt),ensure_ascii=False).encode('utf-8'))
    claims={'claims':[{'factId':f['factId'],'value':f['value']} for f in facts],'limitations':__import__('nl_contract').LIMITS}
    copy_bytes=len(json.dumps(claims,ensure_ascii=False).encode('utf-8'))
    context=options['num_ctx'];reserve=options['num_predict'];framing_allowance=1024
    admissible=input_bytes+framing_allowance+reserve<=context and copy_bytes<=reserve
    telemetry=dict(stage='Narrator',mode='MODEL_VALIDATED_CLAIMS' if admissible else 'DETERMINISTIC_ADMITTED_CLAIMS',requestedContext=context,requestedOutputLimit=reserve,inputUtf8Bytes=input_bytes,claimCopyUtf8Bytes=copy_bytes,framingAllowance=framing_allowance,budgetMethod='CONSERVATIVE_BYTE_ESTIMATE_NOT_TOKENIZER_VERIFIED',budgetStatus='ESTIMATE_ONLY' if admissible else 'MODEL_CALL_WITHHELD_FOR_BUDGET',observedContext=None,observedContextStatus='NOT_OBSERVED',inputTokens=None,outputTokens=None,completionReason='NOT_APPLICABLE' if not admissible else None)
    telemetry.update(configuredContext=context,configuredOutputLimit=reserve,requestStatus='ELIGIBLE_NOT_SENT' if admissible else 'NOT_SENT_DETERMINISTIC')
    if not admissible:telemetry.update(requestedContext=None,requestedOutputLimit=None,observedContextStatus='NOT_APPLICABLE_NO_MODEL_CALL')
    return telemetry,None if admissible else claims

def runtime_response(response,phase,options,budget=None):
    result=dict(budget or {},stage='Planner' if phase=='route' else 'Narrator',mode='MODEL_TYPED_PLAN' if phase=='route' else 'MODEL_VALIDATED_CLAIMS',requestedContext=options['num_ctx'],requestedOutputLimit=options['num_predict'],observedContext=None,observedContextStatus='NOT_OBSERVED',model=response.get('model'),inputTokens=response.get('prompt_eval_count'),outputTokens=response.get('eval_count'),completionReason=response.get('done_reason'),done=response.get('done'),requestStatus='RESPONSE_OBSERVED')
    return result

def observe_runtime(lib,model,digest):
    # Existing locked local HTTP opener, fixed loopback endpoint; advisory only.
    try:
        req=urllib.request.Request('http://127.0.0.1:11434/api/ps',method='GET')
        with lib.CLIENT.open(req,timeout=3) as response:
            raw=response.read(262145)
            if len(raw)>262144:raise ValueError('LIMIT')
            value=json.loads(raw)
        matches=[r for r in value.get('models',[]) if r.get('digest','').removeprefix('sha256:')==digest and (r.get('name')==model or r.get('model')==model)]
        context=matches[0].get('context_length') if len(matches)==1 else None
        return dict(observedContext=context if type(context) is int else None,observedContextStatus='OBSERVED_POST_CALL_ADVISORY' if type(context) is int else 'NOT_OBSERVED',observationSource='POST_CALL_API_PS_MATCHED_NAME_AND_DIGEST')
    except Exception:return dict(observedContext=None,observedContextStatus='NOT_OBSERVED',observationSource='API_PS_UNAVAILABLE_OR_FIELD_ABSENT')
