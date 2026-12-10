import sys,hashlib,types
class AdapterStop(ValueError):pass
frozen=types.SimpleNamespace(AdapterStop=AdapterStop,hashlib=hashlib,EXPECTED_MODELS={'M4':'dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c'})

def reconcile_m4_modelfile(live_show, historical_show):
    """Accept only a permutation of EXACT identical PARAMETER lines at SAME positions.

    All other /api/show fields remain subject to frozen F111 identity checks.
    The original live show is not mutated; original raw hash is retained for audit.
    """
    if not isinstance(live_show, dict) or not isinstance(historical_show, dict):
        raise frozen.AdapterStop('M4_SHOW_SCHEMA_INVALID')
    original=historical_show.get('modelfile')
    observed=live_show.get('modelfile')
    if not isinstance(original,str) or not isinstance(observed,str):
        raise frozen.AdapterStop('M4_MODELFILE_MISSING')
    result={'rawModelfileSha256':frozen.hashlib.sha256(observed.encode('utf-8')).hexdigest(),
            'historicalModelfileSha256':frozen.hashlib.sha256(original.encode('utf-8')).hexdigest(),
            'rawModelfileMatchesHistorical':observed==original,
            'modelfileOrderNormalizationApplied':False,
            'modelfileComparisonRule':'EXACT_MATCH'}
    if observed==original:
        return dict(live_show), result
    delimiter='LICENSE """'
    if original.count(delimiter)!=1 or observed.count(delimiter)!=1:
        raise frozen.AdapterStop('M4_MODELFILE_LICENSE_BOUNDARY_INVALID')
    old_head,_,old_tail=original.partition(delimiter)
    new_head,_,new_tail=observed.partition(delimiter)
    if old_tail!=new_tail:
        raise frozen.AdapterStop('M4_MODELFILE_LICENSE_OR_TRAILER_DRIFT')
    a=old_head.splitlines(keepends=True)
    b=new_head.splitlines(keepends=True)
    if len(a)!=len(b):
        raise frozen.AdapterStop('M4_MODELFILE_HEADER_LENGTH_DRIFT')
    def is_parameter_line(line):
        return line.startswith('PARAMETER ') and line.endswith('\n') and line.count('\n')==1
    old_positions=[i for i,line in enumerate(a) if is_parameter_line(line)]
    new_positions=[i for i,line in enumerate(b) if is_parameter_line(line)]
    if not old_positions or old_positions!=new_positions:
        raise frozen.AdapterStop('M4_MODELFILE_PARAMETER_POSITIONS_DRIFT')
    if sorted(a[i] for i in old_positions)!=sorted(b[i] for i in new_positions):
        raise frozen.AdapterStop('M4_MODELFILE_PARAMETER_LINE_DRIFT')
    if any(a[i]!=b[i] for i in range(len(a)) if i not in old_positions):
        raise frozen.AdapterStop('M4_MODELFILE_NONPARAMETER_HEADER_DRIFT')
    adjusted=dict(live_show)
    adjusted['modelfile']=original
    result['modelfileOrderNormalizationApplied']=True
    result['modelfileComparisonRule']='SAME_PARAMETER_LINES_SAME_POSITIONS_ORDER_ONLY'
    return adjusted,result

def locked_m4_runtime(lib, file):
    lock=lib.load(file)
    if lib.h(lock)!='725055f983fd4283e3c9986133e93ca24cfef47343aae2eb11961f4728107138':
        raise frozen.AdapterStop('F111_LOCK_CANONICAL_HASH_MISMATCH')
    lib.session_identity_view(lock)  # Strict historical two-model lock schema only; no live M3 calls.
    if lock['models']['M4']['tag']!=lib.MODELS['M4'] or lock['models']['M4']['digest']!=frozen.EXPECTED_MODELS['M4']:
        raise frozen.AdapterStop('F111_M4_HISTORICAL_LOCK_MISMATCH')
    if lock['models']['M4']['identityCheck']['stableShowSha256']!=lib.EXPECTED_STABLE['M4']['stableSha256']:
        raise frozen.AdapterStop('F111_M4_HISTORICAL_STABLE_PROFILE_MISMATCH')
    if lib.endpoint('/api/version').get('version')!='0.40.2':
        raise frozen.AdapterStop('OLLAMA_VERSION_DRIFT')
    if not sys.version.startswith('3.13.0 '):
        raise frozen.AdapterStop('PYTHON_VERSION_DRIFT_'+sys.version.split()[0])
    tag=lib.MODELS['M4']
    before=lib.digest(tag)
    observed=lib.endpoint('/api/show',{'model':tag},limit=4*2**20)
    after=lib.digest(tag)
    attested_show, attest=reconcile_m4_modelfile(observed,lock['models']['M4']['show'])
    identity=lib.verify_model_identity('M4',before,after,attested_show)
    if identity['stableShowSha256']!=lock['models']['M4']['identityCheck']['stableShowSha256']:
        raise frozen.AdapterStop('M4_STABLE_SHOW_DIFFERS_FROM_F111_LOCK')
    if lock['models']['M4']['thinking'] is not False or lib.OPTIONS!={'temperature':0,'num_predict':140}:
        raise frozen.AdapterStop('M4_OPTIONS_OR_THINK_DRIFT')
    attest['stableShowSha256']=identity['stableShowSha256']
    return lock, attest
