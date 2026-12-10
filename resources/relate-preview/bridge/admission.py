"""Host-owned, in-process admission state. No agent, database or oracle imports.

The trusted host calls issue after explicit selection. A wire token cannot issue
or validate its own authority. Cross-process IPC and OS lifecycle are separate gates.
"""
from __future__ import annotations
from dataclasses import dataclass, asdict
from copy import deepcopy
import json
import re
import threading
import time
import uuid

class AdmissionError(ValueError):
    pass

def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(',', ':'), allow_nan=False)

@dataclass(frozen=True)
class Snapshot:
    corpus_id: str
    snapshot_id: str
    snapshot_sha256: str
    catalog_sha256: str
    manifest_sha256: str
    revision: int

    def __post_init__(self):
        for value in (self.corpus_id, self.snapshot_id):
            if not isinstance(value, str) or not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]{0,127}', value):
                raise AdmissionError('INVALID_SNAPSHOT_ID')
        for value in (self.snapshot_sha256, self.catalog_sha256, self.manifest_sha256):
            if not isinstance(value, str) or not re.fullmatch(r'[a-f0-9]{64}', value):
                raise AdmissionError('INVALID_SNAPSHOT_HASH')
        if type(self.revision) is not int or self.revision < 0:
            raise AdmissionError('INVALID_REVISION')

class AdmissionLedger:
    """One session owned by a trusted host; serializes operations within this host.

    Uses monotonic deadlines internally; epoch times on wire are informative bindings.
    No method launches a subprocess or reads data from a report target path.
    """
    def __init__(self, snapshot, *, epoch_ms=None, monotonic=None, protocol="wps.relate.bridge/0.1"):
        if not isinstance(snapshot, Snapshot):
            raise AdmissionError('INVALID_SNAPSHOT')
        if protocol not in ('wps.relate.bridge/0.1','wps.relate.bridge/0.2'):
            raise AdmissionError('PROTOCOL_NOT_SUPPORTED')
        self._protocol = protocol
        self._snapshot = snapshot
        self._epoch = epoch_ms or (lambda: int(time.time() * 1000))
        self._clock = monotonic or time.monotonic
        self._lock = threading.RLock()
        self._grants = {}
        self._request_ids = set()
        self._busy = None
        self._blocked = False
        self._leases = {}

    def issue(self, request_id, operation, *, contract_id=None, evidence_id=None, ttl_ms=30000):
        """Trusted-host API only, never an operation exposed on the wire."""
        with self._lock:
            if self._blocked or self._busy:
                raise AdmissionError('SESSION_UNAVAILABLE')
            if not isinstance(request_id, str) or not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]{0,127}', request_id):
                raise AdmissionError('INVALID_REQUEST_ID')
            if request_id in self._request_ids:
                raise AdmissionError('REQUEST_ID_REUSED')
            if operation not in ('investigate_guided', 'get_evidence', 'import_corpus'):
                raise AdmissionError('OPERATION_NOT_AUTHORIZED')
            if operation == 'investigate_guided':
                if not isinstance(contract_id, str) or not re.fullmatch(r'S0[1-9]', contract_id):
                    raise AdmissionError('GUIDED_CONTRACT_REQUIRED')
            elif contract_id is not None:
                raise AdmissionError('CONTRACT_NOT_APPLICABLE')
            if operation == 'get_evidence':
                if not isinstance(evidence_id, str) or not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]{0,127}', evidence_id):
                    raise AdmissionError('EVIDENCE_ID_REQUIRED')
            elif evidence_id is not None:
                raise AdmissionError('EVIDENCE_NOT_APPLICABLE')
            if type(ttl_ms) is not int or not 1 <= ttl_ms <= 480000:
                raise AdmissionError('INVALID_AUTHORIZATION_TTL')
            s = self._snapshot
            now = self._epoch()
            binding = dict(requestId=request_id, operation=operation, contractId=contract_id,
                           corpusId=s.corpus_id, snapshotId=s.snapshot_id,
                           snapshotSha256=s.snapshot_sha256, catalogSha256=s.catalog_sha256,
                           manifestSha256=s.manifest_sha256, activeRevision=s.revision,
                           issuedAtEpochMs=now, expiresAtEpochMs=now + ttl_ms)
            token = uuid.uuid4().hex
            auth = dict(authorizationId=token, binding=binding)
            request = dict(protocol=self._protocol, messageType='request',
                           requestId=request_id, operation=operation, corpusId=s.corpus_id,
                           authorization=auth)
            if contract_id is not None:
                request['intent'] = dict(mode='GuidedInvestigation', contractId=contract_id,
                                         selectionSource='UserSelectedCatalogQuestion', catalogSha256=s.catalog_sha256)
            if evidence_id is not None:
                request['evidenceId'] = evidence_id
            self._grants[token] = dict(request=deepcopy(request), snapshot=s,
                                      deadline=self._clock() + ttl_ms / 1000, used=False)
            self._request_ids.add(request_id)
            return deepcopy(request)

    def consume(self, request):
        with self._lock:
            if self._blocked or self._busy:
                raise AdmissionError('SESSION_UNAVAILABLE')
            try:
                token = request['authorization']['authorizationId']
                grant = self._grants[token]
                equal = canonical(request) == canonical(grant['request'])
            except (KeyError, TypeError, ValueError):
                raise AdmissionError('AUTHORIZATION_MISMATCH') from None
            if grant['used']:
                raise AdmissionError('AUTHORIZATION_REPLAY')
            if self._clock() >= grant['deadline']:
                raise AdmissionError('AUTHORIZATION_EXPIRED')
            if grant['snapshot'] != self._snapshot:
                raise AdmissionError('SNAPSHOT_CHANGED')
            if not equal:
                raise AdmissionError('AUTHORIZATION_MISMATCH')
            grant['used'] = True
            lease = uuid.uuid4().hex
            self._leases[lease] = dict(snapshot=self._snapshot, token=token, cancelled=False,
                                       completed=False, published=False)
            self._busy = lease
            return lease

    def _active(self, lease):
        state = self._leases.get(lease)
        if self._blocked or self._busy != lease or not state or state['completed']:
            raise AdmissionError('LEASE_NOT_ACTIVE')
        if state['snapshot'] != self._snapshot:
            raise AdmissionError('SNAPSHOT_CHANGED')
        return state

    def cancel(self, lease, *, stop_confirmed):
        with self._lock:
            state = self._active(lease)
            state['cancelled'] = True
            state['completed'] = True
            self._busy = None
            if stop_confirmed is not True:
                self._blocked = True

    def finish(self, lease, *, success, final_guards_verified):
        """Trusted host supplies actual outcomes; returns permission to publish once.

        Does not manufacture a COMPLETE envelope or resolve documentary evidence.
        """
        with self._lock:
            state = self._active(lease)
            state['completed'] = True
            self._busy = None
            state['published'] = success is True and final_guards_verified is True and not state['cancelled']
            return state['published']

    def activate_import(self, lease, snapshot, *, final_guards_verified):
        with self._lock:
            state = self._active(lease)
            grant = self._grants[state['token']]
            if grant['request']['operation'] != 'import_corpus':
                raise AdmissionError('IMPORT_LEASE_REQUIRED')
            if final_guards_verified is not True:
                raise AdmissionError('FINAL_GUARDS_REQUIRED')
            if not isinstance(snapshot, Snapshot) or snapshot.revision != self._snapshot.revision + 1:
                raise AdmissionError('REVISION_MUST_ADVANCE_ONCE')
            self._snapshot = snapshot
            state['completed'] = True
            self._busy = None
            # Pending authorizations remain in the ledger for audit, but their
            # old snapshot binding can no longer be consumed.

    def check_result_binding(self, lease, snapshot):
        """Recheck before host consumes evidence; never trusts a response's flags."""
        with self._lock:
            state = self._active(lease)
            if snapshot != state['snapshot']:
                raise AdmissionError('RESULT_SNAPSHOT_MISMATCH')

    def check_request_binding(self, lease, request):
        """Bind downstream capture to the exact host-admitted request, not an echo."""
        with self._lock:
            state = self._active(lease)
            grant = self._grants[state['token']]
            try:
                matches = canonical(request) == canonical(grant['request'])
            except (TypeError, ValueError):
                matches = False
            if not matches:
                raise AdmissionError('AUTHORIZATION_MISMATCH')
