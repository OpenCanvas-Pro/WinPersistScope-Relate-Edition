"""Bind real admitted Relate returns to one host-authorized investigation.

No oracle/renderer vectors are imported. Private pending records are only released
by the controller after the frozen guard's final checks and host binding recheck.
"""
from __future__ import annotations
from dataclasses import dataclass
import hashlib
import json
from copy import deepcopy

class EvidenceError(ValueError):
    pass

def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(',', ':'), ensure_ascii=False, allow_nan=False).encode('utf-8')

def digest(value):
    return hashlib.sha256(value).hexdigest()

@dataclass(frozen=True)
class AdmittedRows:
    binding: bytes
    template_id: str
    query_sha256: str
    rows_utf8: bytes
    rows_sha256: str
    source_pointers: tuple[str, ...]

    def copy(self):
        return dict(binding=json.loads(self.binding), templateId=self.template_id,
                    querySha256=self.query_sha256, rowsSha256=self.rows_sha256,
                    rows=json.loads(self.rows_utf8), sourcePointers=list(self.source_pointers))

_PUBLISHED_CAPABILITY = object()

class PublishedEvidence:
    """Owned final bytes issued only by the trusted capture path, not a wire DTO.

    This boundary prevents accidental test/oracle dictionaries becoming runtime
    answers; it is not a sandbox against hostile Python code in the same process.
    """
    def __init__(self, encoded, capability):
        if capability is not _PUBLISHED_CAPABILITY:
            raise EvidenceError('CAPTURE_ISSUANCE_REQUIRED')
        self.__encoded = bytes(encoded)
    def copy_payload(self):
        return json.loads(self.__encoded)
    def __getitem__(self, key):
        return self.copy_payload()[key]

class EvidenceSession:
    def __init__(self, host, lease, request, snapshot):
        host.check_request_binding(lease, request)
        host.check_result_binding(lease, snapshot)
        self._host, self._lease, self._snapshot = host, lease, snapshot
        self._request = canonical(request)
        self._pending = []
        self._published = False
        self._failed = None
        self._sealed = None

    def fail(self, code):
        if self._failed is None:
            self._failed = code
        self._pending.clear()
        self._sealed = None
        raise EvidenceError(self._failed)

    def _check(self):
        if self._failed:
            raise EvidenceError(self._failed)
        if self._published:
            raise EvidenceError('EVIDENCE_ALREADY_PUBLISHED')
        self._host.check_request_binding(self._lease, json.loads(self._request))
        self._host.check_result_binding(self._lease, self._snapshot)

    def admit(self, template_id, query, rows, audit):
        """Internal controller call only, after Guard.fetch returns verified rows."""
        self._check()
        request = json.loads(self._request)
        binding = request['authorization']['binding']
        encoded = canonical(rows)
        pointers = tuple(sorted({v for row in rows for k, v in row.items()
                                 if 'pointer' in k and isinstance(v, str) and v.startswith('/') and len(v) > 1}))
        if audit.get('status') != 'VERIFIED' or audit.get('template') != template_id:
            self.fail('ROW_ADMISSION_NOT_VERIFIED')
        if audit.get('case') != binding['contractId']:
            self.fail('ROW_CONTRACT_MISMATCH')
        query_hash = digest(query.encode('utf-8'))
        if query_hash != audit.get('query_sha256') or digest(encoded) != audit.get('rows_sha256'):
            self.fail('ROW_OR_QUERY_HASH_MISMATCH')
        if len(rows) != audit.get('rows') or list(pointers) != audit.get('source_pointers'):
            self.fail('ROW_AUDIT_MISMATCH')
        if any(x.template_id == template_id for x in self._pending):
            self.fail('DUPLICATE_EVIDENCE_TEMPLATE')
        # Store owned immutable bytes, not backend/model-owned containers.
        bound = dict(binding, templateId=template_id)
        self._pending.append(AdmittedRows(canonical(bound), template_id, query_hash,
                                         encoded, digest(encoded), pointers))

    def release(self, *, guard, investigation):
        """Controller-only finalization; no release after failure/cancel/stale lease."""
        self._check()
        binding = json.loads(self._request)['authorization']['binding']
        guard.graph('after')
        integrity = guard.finish()
        if (integrity['integrity_failure'] or not integrity['database_hashes_equal'] or
            integrity['database_sha256_before'] != binding['snapshotSha256'] or
            integrity['database_sha256_after'] != binding['snapshotSha256']):
            self.fail('FINAL_INTEGRITY_FAILED')
        checks = integrity['graph_checks']
        if len(checks) != 2 or [x['phase'] for x in checks] != ['before', 'after'] or not all(x['exact_match'] for x in checks):
            self.fail('FINAL_GRAPH_GUARDS_MISSING')
        if (investigation['case'] != binding['contractId'] or
            investigation['status'] != 'GATE_ASSISTED_STOP_PASS' or
            investigation['stop_source'] != 'G03_SUPERVISOR' or
            investigation['stop_state'] != guard.g.CASES[binding['contractId']][2] or
            investigation['fallback'] is not None or not investigation['oracle_matched_read_rows']):
            self.fail('INVESTIGATION_NOT_PUBLISHABLE')
        if not self._pending or len(self._pending) != integrity['verified_template_reads']:
            self.fail('LIVE_EVIDENCE_MISSING')
        self._check()
        # The host lease is consumed only after final checks; this is not a
        # response to claims supplied by a model or external suggestion producer.
        payload = dict(protocol='wps.relate.bound-evidence/0.1',
                       request=json.loads(self._request), investigation=deepcopy(investigation),
                       admittedRows=[x.copy() for x in self._pending], integrity=deepcopy(integrity))
        if not self._host.finish(self._lease, success=True, final_guards_verified=True):
            self.fail('HOST_PUBLICATION_REFUSED')
        self._sealed = canonical(payload)
        self._published = True
        self._pending.clear()
        return PublishedEvidence(self._sealed, _PUBLISHED_CAPABILITY)

    def peek(self):
        # A renderer/transport must not obtain intermediate observations.
        if self._sealed is None:
            raise EvidenceError('FINAL_GUARDS_NOT_COMPLETE')
        return PublishedEvidence(self._sealed, _PUBLISHED_CAPABILITY)


def capture_guard_type(upstream):
    """New adapter; superclass sources/queries/decisions stay byte-identical."""
    class CaptureGuard(upstream.Guard):
        def __init__(self, *args, evidence_session, case_id, **kwargs):
            super().__init__(*args, **kwargs)
            self._evidence = evidence_session
            self.case = case_id
            self._allowed = frozenset(self.g.CASES[case_id][1])

        def query(self, query, *, kind, template=None):
            self._evidence._check()
            return super().query(query, kind=kind, template=template)

        def fetch(self, template_id, *, query, case_id):
            if case_id != self.case or template_id not in self._allowed:
                self.fail('TEMPLATE_OUTSIDE_SELECTED_CONTRACT')
            rows = super().fetch(template_id, query=query, case_id=case_id)
            audit = self.audit[-1]
            self._evidence.admit(template_id, query, rows, audit)
            return rows
    return CaptureGuard
