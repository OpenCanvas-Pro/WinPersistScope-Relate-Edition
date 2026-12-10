"""Product-only scoped authorization around the isolated product NL runtime.

No authorization is inferred from question/model output. The WPF opt-in creates
a short-lived, snapshot-bound capability. The reused host guards still revalidate
every plan, token, template, answerability contract, receipt and lifecycle.
"""
import argparse
import hmac
import json
import msvcrt
import os
import re
import secrets
import sys
import time
import uuid
import product_nl_runtime as core

SCOPE = 'PRODUCT_BOUNDED_READ_ONLY'
TTL = 1800
MAX_EXECUTIONS = 20


def scope_path(p, scope_id):
    core.need(isinstance(scope_id, str) and re.fullmatch('[a-f0-9]{32}', scope_id), 'PRODUCT_SCOPE_ID')
    return p['workRoot'] / 'product-scopes' / (scope_id + '.json')


def write_new(path, value):
    with path.open('xb') as output:
        output.write(core.canonical(value))


def validate_scope(scope, token, active, now):
    core.need(scope.get('semanticPolicy') == core.semantic.identity(), 'SEMANTIC_CONTRACT_STALE')
    core.need(scope.get('scope') == SCOPE and scope.get('approved') is True, 'PRODUCT_OPT_IN_REQUIRED')
    core.need(isinstance(token, str) and hmac.compare_digest(core.digest(token.encode()), scope['tokenSha256']), 'PRODUCT_SCOPE_TOKEN')
    core.need(not scope.get('revoked') and now < scope['expiresEpoch'], 'PRODUCT_SCOPE_EXPIRED_OR_REVOKED')
    core.need(scope['snapshot'] == active['snapshot'], 'PRODUCT_SCOPE_SNAPSHOT_CHANGED')
    core.need(type(scope['used']) is int and 0 <= scope['used'] < MAX_EXECUTIONS, 'PRODUCT_SCOPE_LIMIT')


def execute(selection, profile_path):
    op = selection.get('operation')
    if os.environ.get('WPS_PRODUCT_OPERATIONAL_MODE')=='PRODUCT_GOVERNED_READ_ONLY':core.need(op in ('investigate','cancel','revoke_scope'),'LEGACY_AUTHORITY_NOT_ADMITTED')
    if op=='investigate':
        from product_operational_admission import ProductAuthority
        p=core.profile(profile_path)
        result=core.host(selection,profile_path,authority=ProductAuthority(p))
        folder=p['workRoot']/'nl'/selection['planId']
        if (folder/'operational-admission.json').exists():
            authority=ProductAuthority(p);authority.check()
            admission=core.load(folder,'operational-admission.json')
            result.update(operationalMode='PRODUCT_GOVERNED_READ_ONLY',operationalAdmissionSha256=core.digest(core.canonical(admission)),sessionGeneration=authority.context['generation'])
            core.save(folder,'operational-outcome.json',dict(schema='wps.smith.operational-outcome/1',state=result['state'],admissionSha256=core.digest(core.canonical(admission)),resultSha256=core.digest(core.canonical(result)),publicationSha256=result.get('publicationSha256'),modelInvocationCount=None,relateQueryCount=None))
        return result
    if op in ('plan', 'execute', 'cancel'):
        return core.host(selection, profile_path)
    p = core.profile(profile_path)
    core.check_session(p)
    if op == 'authorize_scope':
        core.need(set(selection) == {'operation', 'approved', 'scope'} and selection['approved'] is True and selection['scope'] == SCOPE, 'PRODUCT_OPT_IN_REQUIRED')
        a = core.current(p)  # identity admission only: no model call or query
        scope_id, token = uuid.uuid4().hex, secrets.token_hex(24)
        path = scope_path(p, scope_id)
        path.parent.mkdir(exist_ok=True)
        record = dict(semanticPolicy=core.semantic.identity(), scope=SCOPE, approved=True, snapshot=a['snapshot'], createdEpoch=time.time(),
                      expiresEpoch=time.time() + TTL, tokenSha256=core.digest(token.encode()),
                      used=0, revoked=False, maxExecutions=MAX_EXECUTIONS,
                      operations=list(core.OPS), maxRows=32, maxHops=1,
                      consistencyReadLimit=64, retries=0, origin='WPF_EXPLICIT_OPT_IN')
        write_new(path, record)
        return dict(state='PRODUCT_SCOPE_AUTHORIZED', scopeId=scope_id, scopeToken=token,
                    snapshot=a['snapshot'], expiresEpoch=record['expiresEpoch'], maxExecutions=MAX_EXECUTIONS)
    core.need(op in ('execute_scoped', 'revoke_scope'), 'PRODUCT_OPERATION_UNKNOWN')
    required = {'operation', 'scopeId', 'scopeToken'}
    if op == 'execute_scoped':
        required |= {'planId', 'consentToken'}
    core.need(set(selection) == required, 'PRODUCT_SCOPE_FIELDS')
    path = scope_path(p, selection['scopeId'])
    with path.with_suffix('.lock').open('a+b') as lock:
        if os.fstat(lock.fileno()).st_size == 0:
            lock.write(b'0'); lock.flush()
        lock.seek(0); msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        scope = core.strict(path.read_bytes())
        core.need(hmac.compare_digest(core.digest(selection['scopeToken'].encode()), scope['tokenSha256']), 'PRODUCT_SCOPE_TOKEN')
        if op == 'revoke_scope':
            scope['revoked'] = True
            path.write_bytes(core.canonical(scope))
            return {'state': 'PRODUCT_SCOPE_REVOKED'}
        # Scope lock remains held; core acquires session lock once and prepares before reservation.
        def reserve(prepared, active, commit):
            validate_scope(scope, selection['scopeToken'], active, time.time())
            record=core.strict(prepared.record_bytes);plan=record['plan']
            core.need(record['active']['snapshot']==scope['snapshot'],'PRODUCT_SCOPE_SNAPSHOT_CHANGED')
            core.need(record['created']>=scope['createdEpoch'],'PRODUCT_PLAN_PREDATES_SCOPE')
            core.need(plan['operation'] in core.OPS and plan['maxHops']==1 and plan['maxRows']<=32,'PRODUCT_PLAN_OUTSIDE_SCOPE')
            core.need(not (p['workRoot']/'nl'/record['planId']/'cancel').exists(),'USER_CANCELLED')
            if not commit:return
            folder=p['workRoot']/'nl'/record['planId']
            write_new(folder/'product-authorization.json',dict(scope=SCOPE,scopeId=selection['scopeId'],snapshot=scope['snapshot'],questionSha256=record['questionSha256'],planSha256=core.digest(core.canonical(plan)),semanticBindingSha256=prepared.binding_sha256,expiresEpoch=min(scope['expiresEpoch'],record['created']+600),atEpoch=time.time(),ordinal=scope['used']+1,mode='AUTOMATIC_READ_ONLY',retries=0))
            scope['used']+=1
            path.write_bytes(core.canonical(scope))
        validate_scope(scope, selection['scopeToken'], core.current(p), time.time())
        return core.host(dict(operation='execute',planId=selection['planId'],consentToken=selection['consentToken'],approved=True),profile_path,reserve=reserve)



def diagnostics(selection, profile_path):
    plan_id=selection.get('planId')
    if not isinstance(plan_id,str) or not re.fullmatch('[a-f0-9]{32}',plan_id):return None
    try:
        p=core.profile(profile_path);folder=p['workRoot']/'nl'/plan_id
        stages=[];lifecycle=[]
        for phase,title in [('route','Planner'),('retrieve','Retrieval'),('generate','Narrator')]:
            if (folder/(phase+'-transport.json')).exists():
                transport=core.load(folder,phase+'-transport.json');lifecycle.append(dict(stage=title,stopConfirmed=transport.get('stopConfirmed'),remainingJobProcesses=transport.get('remainingJobProcesses'),reason=transport.get('reason'),externalCompletionConfirmed=transport.get('externalCompletionConfirmed'),planId=transport.get('planId')))
            if not (folder/(phase+'-latency.json')).exists():continue
            raw=core.load(folder,phase+'-latency.json');worker=raw.get('worker') or {}
            value=worker.get('runtime') or dict(stage=title,mode='BOUNDED_READ_ONLY' if phase=='retrieve' else 'NOT_OBSERVED',requestedContext=None,observedContext=None,inputTokens=(worker.get('ollama') or {}).get('prompt_eval_count'),outputTokens=(worker.get('ollama') or {}).get('eval_count'),completionReason=None)
            stages.append(dict(value,telemetryStatus=raw.get('workerTimingStatus','UNAVAILABLE')))
        admitted=None;retrieval=dict(status="NOT_OBSERVED")
        if (folder/'publication.json').exists():
            publication=core.load(folder,'publication.json');admitted=len(publication['facts'])
            if publication.get('protocol')=='wps.relate.nl-host-evidence/1' and publication.get('backendExecution')=='LIVE_READ_ONLY':retrieval=dict(status='HOST_ADMITTED',factCount=admitted,snapshot=publication['snapshot'])
        return dict(stages=stages,lifecycle=lifecycle,retrieval=retrieval,admittedFactCount=admitted,model=core.MODEL,modelDigest=core.MODEL_SHA,answerRendering='DETERMINISTIC_ENGLISH_FROM_VALIDATED_CLAIMS',retries=0)
    except Exception:return dict(status='NOT_OBSERVED')



def cancelled_result(selection, profile_path, code=None):
    plan_id=selection.get('planId')
    if selection.get('operation') not in ('plan','execute','execute_scoped','investigate') or not isinstance(plan_id,str) or not re.fullmatch('[a-f0-9]{32}',plan_id):return None
    p=core.profile(profile_path);folder=p['workRoot']/'nl'/plan_id
    if not (folder/'cancel').exists():return None
    stages=[]
    for phase in ('route','retrieve','generate'):
        if (folder/(phase+'-transport.json')).exists():
            t=core.load(folder,phase+'-transport.json')
            stages.append(dict(phase=phase,planId=t.get('planId'),workerStopConfirmed=t.get('stopConfirmed'),remainingJobProcesses=t.get('remainingJobProcesses'),externalCompletionConfirmed=t.get('externalCompletionConfirmed')))
    confirmed=bool(stages) and all(t['planId']==plan_id and t['workerStopConfirmed'] is True and type(t['remainingJobProcesses']) is int and t['remainingJobProcesses']==0 and t['externalCompletionConfirmed'] is True for t in stages)
    if not stages and code=='CANCELLED_BEFORE_WORKER':confirmed=True
    confirmed=confirmed and not (p['workRoot']/'blocked.json').exists() and not (folder/'model-active').exists()
    if not confirmed:
        if not (p['workRoot']/'blocked.json').exists():write_new(p['workRoot']/'blocked.json',dict(reason='Product cancellation termination unconfirmed',planId=plan_id,requiredTermination=stages))
        return dict(state='TECHNICAL_FAILURE',reason='SESSION_BLOCKED_STOP_UNCONFIRMED',planId=plan_id,terminationConfirmed=False,requiredTermination=stages,answerPromoted=False)
    # Only reached after core.host has returned/raised and released its lock.
    result=dict(state='CANCELLED',reason='USER_CANCELLED',planId=plan_id,terminationConfirmed=True,requiredTermination=stages,answerPromoted=False,retries=0)
    if not (folder/'cancellation.json').exists():write_new(folder/'cancellation.json',result)
    return result


def scope_status(selection,profile_path):
    try:
        p=core.profile(profile_path);record=core.strict(scope_path(p,selection['scopeId']).read_bytes())
        core.need(hmac.compare_digest(core.digest(selection['scopeToken'].encode()),record['tokenSha256']),'PRODUCT_SCOPE_TOKEN')
        core.need(record['scope']==SCOPE and type(record['used']) is int and 0<=record['used']<=MAX_EXECUTIONS,'PRODUCT_SCOPE_FIELDS')
        return dict(configuredLimit=MAX_EXECUTIONS,used=record['used'],remaining=MAX_EXECUTIONS-record['used'],expiresEpoch=record['expiresEpoch'],revoked=record['revoked'],source='HOST_SCOPE_RECORD')
    except Exception:return None


if __name__ == '__main__':
    parser = argparse.ArgumentParser(); parser.add_argument('--profile', required=True)
    args = parser.parse_args()
    selection={}
    try:
        raw = sys.stdin.buffer.read(65537)
        core.need(len(raw) <= 65536, 'INPUT_LIMIT')
        selection=core.strict(raw)
        result=execute(selection,args.profile)
        result=cancelled_result(selection,args.profile) or result
        detail=diagnostics(selection,args.profile)
        if detail is not None:result['executionDiagnostics']=detail
        authorization=scope_status(result if result.get('state')=='PRODUCT_SCOPE_AUTHORIZED' else selection,args.profile)
        if authorization is not None:result['authorizationStatus']=authorization
        print(json.dumps(result,ensure_ascii=False,allow_nan=False))
    except Exception as error:
        # Never expose arbitrary exception contents, paths or model text as guidance.
        code = str(error) if isinstance(error, ValueError) and re.fullmatch('[A-Z][A-Z0-9_]{0,90}', str(error)) else 'LOCAL_RUNTIME_OR_IDENTITY_FAILURE'
        failure=cancelled_result(selection,args.profile,code) if code in ('USER_CANCELLED','CANCELLED_BEFORE_WORKER','SESSION_BLOCKED_STOP_UNCONFIRMED') else None
        failure=failure or dict(state='TECHNICAL_FAILURE',reason=code)
        failure.update(executionDiagnostics=diagnostics(selection,args.profile),authorizationStatus=scope_status(selection,args.profile))
        print(json.dumps(failure))
        sys.exit(2)
