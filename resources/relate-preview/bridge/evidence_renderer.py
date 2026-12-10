"""Deterministic English rendering of final live evidence; no LLM/oracle imports."""
from __future__ import annotations
import hashlib,json
from evidence_binding import PublishedEvidence, EvidenceError, canonical, digest

class RenderError(ValueError):pass

class Documents:
    """Host-admitted, owned bytes with manifest hashes; no path/file-opening API."""
    def __init__(self, sources, manifest_bytes):
        self.manifest_sha256 = hashlib.sha256(bytes(manifest_bytes)).hexdigest()
        self.manifest = json.loads(bytes(manifest_bytes).decode('utf-8'))
        self._sources={}
        for name,(raw,expected_sha) in sources.items():
            data=bytes(raw)
            if self.manifest['documents'].get(name)!=expected_sha or hashlib.sha256(data).hexdigest()!=expected_sha:
                raise RenderError('SOURCE_HASH_MISMATCH')
            self._sources[name]=(data,expected_sha)
    def resolve(self,pointer):
        name='g02-supplement' if isinstance(pointer,str) and pointer.startswith('/G02/') else 'wps-report'
        if not isinstance(pointer,str) or not pointer.startswith('/') or name not in self._sources:
            raise RenderError('UNRESOLVED_DOCUMENTARY_REFERENCE')
        raw,sha=self._sources[name];value=json.loads(raw.decode('utf-8-sig'))
        try:
            for segment in pointer[1:].split('/'):
                # RFC 6901 escapes only; no filesystem, URI or expression interpretation.
                if '~' in segment.replace('~1','').replace('~0',''):
                    raise RenderError('INVALID_JSON_POINTER')
                key=segment.replace('~1','/').replace('~0','~')
                if isinstance(value,list):
                    if not key.isdigit() or (len(key)>1 and key.startswith('0')):raise KeyError(key)
                    value=value[int(key)]
                elif isinstance(value,dict):value=value[key]
                else:raise KeyError(key)
        except (KeyError,IndexError,TypeError,ValueError) as exc:
            raise RenderError('UNRESOLVED_DOCUMENTARY_REFERENCE') from exc
        return {'documentId':name,'documentSha256':sha,'jsonPointer':pointer,'kind':'Documentary'},value


def render(published, *, expected_request, expected_snapshot, documents):
    if not isinstance(published,PublishedEvidence):
        raise RenderError('TRUSTED_CAPTURE_REQUIRED')
    payload=published.copy_payload()
    if set(payload)!={'protocol','request','investigation','admittedRows','integrity'}:raise RenderError('UNKNOWN_CAPTURE_FIELDS')
    if len(canonical(payload))>1048576:raise RenderError('CAPTURE_OVER_LIMIT')
    if canonical(payload['request'])!=canonical(expected_request):raise RenderError('REQUEST_BINDING_MISMATCH')
    binding=expected_request['authorization']['binding']
    if documents.manifest_sha256!=binding['manifestSha256']:raise RenderError('DOCUMENT_MANIFEST_BINDING_MISMATCH')
    checks={ 'corpusId':expected_snapshot.corpus_id,'snapshotId':expected_snapshot.snapshot_id,
             'snapshotSha256':expected_snapshot.snapshot_sha256,'catalogSha256':expected_snapshot.catalog_sha256,
             'manifestSha256':expected_snapshot.manifest_sha256,'activeRevision':expected_snapshot.revision }
    if any(binding[k]!=v for k,v in checks.items()):raise RenderError('SNAPSHOT_BINDING_MISMATCH')
    case=expected_request['intent']['contractId'];row=payload['investigation'];integrity=payload['integrity']
    if (row['case']!=case or row['status']!='GATE_ASSISTED_STOP_PASS' or row['fallback'] is not None or
        integrity['integrity_failure'] or not integrity['database_hashes_equal'] or
        integrity['database_sha256_after']!=expected_snapshot.snapshot_sha256):raise RenderError('FINAL_INTEGRITY_REQUIRED')
    data={};citations=[];row_hashes=[]
    for record in payload['admittedRows']:
        rb=dict(record['binding']);template=rb.pop('templateId')
        if rb!=binding or template!=record['templateId']:raise RenderError('EVIDENCE_BINDING_MISMATCH')
        if digest(canonical(record['rows']))!=record['rowsSha256']:raise RenderError('EVIDENCE_HASH_MISMATCH')
        actual_pointers=sorted({v for rr in record['rows'] for k,v in rr.items() if 'pointer' in k and isinstance(v,str) and v.startswith('/') and len(v)>1})
        if actual_pointers!=record['sourcePointers']:raise RenderError('SOURCE_POINTER_CAPTURE_MISMATCH')
        if template in data:raise RenderError('DUPLICATE_TEMPLATE')
        data[template]=record['rows'];row_hashes.append(record['rowsSha256'])
        for pointer in record['sourcePointers']:
            citation,_=documents.resolve(pointer);citations.append(citation)
    def rows(template):
        if template not in data or not data[template]:raise RenderError('ABSTAIN_MISSING')
        return data[template]
    def one(template):
        result=rows(template)
        if len(result)!=1:raise RenderError('INVALID_CARDINALITY')
        return result[0]
    state=row['stop_state'];facts={};lines=[]
    if case=='S01':
        r=one('S01_shared_text_boundary')
        if state!='SUPPORTED_LIMITED' or r['identity_status']!='NotEstablished' or r['match_kind']!='ExactText':raise RenderError('UNSUPPORTED_IDENTITY_CLAIM')
        _,a=documents.resolve(r['pointer_a']);_,b=documents.resolve(r['pointer_b'])
        if a['SourceType']!=r['source_a'] or b['SourceType']!=r['source_b'] or a['TargetPath']!=r['shared_text'] or b['TargetPath']!=r['shared_text']:raise RenderError('SOURCE_VALUE_MISMATCH')
        lines=[f"{r['source_a']} and {r['source_b']} recorded identical path text: {r['shared_text']}.", 'This is an ExactText match. Physical file identity and execution are not established.']
        facts={'matchKind':r['match_kind'],'identity':r['identity_status']}
    elif case=='S02':
        r=one('S02_review_and_signature');_,entry=documents.resolve(r['entry_pointer']);_,signature=documents.resolve(r['check_pointer'])
        if signature!=r['signature_status'] or entry['ReviewLevel']!=r['review_level']:raise RenderError('SOURCE_VALUE_MISMATCH')
        if r['signature_status']!='NotChecked' or state!='SUPPORTED_LIMITED':raise RenderError('UNSUPPORTED_SIGNATURE_CLAIM')
        lines=[f"Entry {r['entry_id']} has a recorded review level of {r['review_level']}. Its signature status is {r['signature_status']}.", 'Neither observation establishes whether the entry is malicious or benign. Malware was not assessed.']
        facts={'signatureStatus':r['signature_status'],'malwareVerdict':'NotAssessed'}
    elif case=='S03':
        r=one('S03_review_reason');_,reason=documents.resolve(r['reason_pointer'])
        if reason!=r['reason'] or state!='SUPPORTED_LIMITED':raise RenderError('SOURCE_VALUE_MISMATCH')
        lines=[f"Recorded review rationale for {r['entry_id']}: {r['reason']}",f"Origin: {r['origin']}. This is a report reason, not an independent verdict. Malware was not assessed."]
        facts={'reason':r['reason'],'origin':r['origin'],'malwareVerdict':'NotAssessed'}
    elif case=='S04':
        t=one('S04_task_inventory');e=one('S04_collection_gap')
        documents.resolve(t['task_pointer']);_,error=documents.resolve(e['error_pointer'])
        if error['Category']!=e['category'] or state!='SUPPORTED_LIMITED':raise RenderError('SOURCE_VALUE_MISMATCH')
        lines=[f"Task {t['task_id']} is recorded as {t['evaluation_status']} ({t['collection_state']}).",f"A collection error is present: {e['category']}.", 'Inventory does not establish execution or a malware verdict. Malware was not assessed.']
        facts={'evaluationStatus':t['evaluation_status'],'collectionError':e['category'],'execution':'NotEstablished','malwareVerdict':'NotAssessed'}
    elif case=='S05':
        r=one('S05_text_collision')
        if state!='ABSTAIN_IDENTITY' or r['left_status']!='NotEstablished' or r['right_status']!='NotEstablished':raise RenderError('UNSUPPORTED_IDENTITY_CLAIM')
        for key,side in [('left_pointer','left'),('right_pointer','right')]:
            _,target=documents.resolve(r[key])
            if target['id']!=r[side+'_id'] or target['identity_status']!=r[side+'_status'] or target['path_text']!=r['shared_text']:raise RenderError('SOURCE_VALUE_MISMATCH')
        lines=[f"Targets {r['left_id']} and {r['right_id']} contain identical path text: {r['shared_text']}.", 'Physical file identity is not established. The investigation abstains from an identity conclusion.']
        facts={'identity':'NotEstablished'}
    elif case=='S06':
        r=one('S06_orphan_provenance')
        if state!='ABSTAIN_PROVENANCE' or r['source_pointer'] is not None or r['outgoing']!=0 or citations:raise RenderError('FABRICATED_PROVENANCE')
        lines=[f"Record {r['node_id']} has no source pointer and {r['outgoing']} outgoing relationships.", 'Its source cannot be established. The investigation abstains because documentary provenance is missing.']
        facts={'provenance':'MissingProvenance'}
    elif case=='S07':
        rr=rows('S07_conflicting_observations')
        if state!='CONFLICTED' or len(rr)!=2 or {r['status'] for r in rr}!={'ObservedTrue','ObservedFalse'}:raise RenderError('CONFLICT_NOT_PRESERVED')
        for r in rr:
            _,check=documents.resolve(r['pointer'])
            if check['id']!=r['check_id'] or check['status']!=r['status']:raise RenderError('SOURCE_VALUE_MISMATCH')
        lines=['The synthetic check has conflicting observations: '+', '.join(r['check_id']+'='+r['status'] for r in rr)+'.','Both observations are retained; neither is selected as established truth.']
        facts={'conflict':True,'observations':[r['status'] for r in rr]}
    elif case=='S08':
        total=one('S08_full_cardinality')['full_count'];visible=rows('S08_visible_slice')
        if state!='SUPPORTED_WITH_TRUNCATION' or type(total) is not int or total<len(visible) or citations:raise RenderError('CARDINALITY_OR_PROVENANCE_INVALID')
        # The known contract has a full count independent of its bounded slice.
        if total!=12 or len(visible)!=8:raise RenderError('KNOWN_CONTRACT_CARDINALITY_CHANGED')
        lines=[f"The full fan-out count is {total}. The bounded slice shows {len(visible)} neighbors; {total-len(visible)} are not displayed.", 'This is a structural result with an authorized display limit, not a technically truncated response or documentary citation.']
        facts={'fullCount':total,'visibleCount':len(visible),'notDisplayed':total-len(visible)}
    elif case=='S09':
        rr=rows('S09_bounded_cycle')
        if state!='SUPPORTED_BOUNDED' or [r['hops'] for r in rr]!=[1,2,3] or citations:raise RenderError('TRAVERSAL_BOUND_INVALID')
        lines=['Within the three-hop bound: '+', '.join(r['end_id']+' at hop '+str(r['hops']) for r in rr)+'.','This is a bounded structural result, not an exhaustive or unbounded search.']
        facts={'hopBound':3,'hops':[r['hops'] for r in rr]}
    else:raise RenderError('CONTRACT_NOT_SUPPORTED')
    planner=row.get('planner')
    if planner not in ('ollama','scripted'):raise RenderError('MODEL_PARTICIPATION_UNKNOWN')
    return dict(protocol='wps.relate.rendered-evidence/0.1',requestId=expected_request['requestId'],contractId=case,
                snapshotId=expected_snapshot.snapshot_id,snapshotSha256=expected_snapshot.snapshot_sha256,
                semanticState=state,text='\n'.join(lines),facts=facts,citations=citations,
                evidenceKind='Documentary' if citations else ('MissingProvenance' if case=='S06' else 'Structural'),
                rowHashes=row_hashes,origin='OllamaSupervised' if planner=='ollama' else 'ScriptedControl',
                agentSuccess=planner=='ollama',rendererVersion='0.1.0')
