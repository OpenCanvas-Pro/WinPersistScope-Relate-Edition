"""Trust-limited delegation from the owning host to exactly one worker process."""
import hashlib,hmac,json,time
from evidence_binding import canonical
from admission import AdmissionError

class WorkerDelegation:
    """One host-signed request. No issue API and no authority from request flags.

    Key arrives only via the inherited environment of the controlled child. This
    is a local IPC boundary, not protection against a hostile same-user process.
    """
    def __init__(self, ticket, key, snapshot):
        expected=hmac.new(key,canonical(ticket['body']),hashlib.sha256).hexdigest()
        if not hmac.compare_digest(ticket['mac'],expected):raise AdmissionError('AUTHORIZATION_MISMATCH')
        self.body=ticket['body'];self.snapshot=snapshot;self.used=False;self.active=False
        binding=self.body['request']['authorization']['binding']
        expected_binding={'corpusId':snapshot.corpus_id,'snapshotId':snapshot.snapshot_id,'snapshotSha256':snapshot.snapshot_sha256,'catalogSha256':snapshot.catalog_sha256,'manifestSha256':snapshot.manifest_sha256,'activeRevision':snapshot.revision}
        if any(binding[k]!=v for k,v in expected_binding.items()):raise AdmissionError('AUTHORIZATION_MISMATCH')
        if time.time()*1000>=binding['expiresAtEpochMs']:raise AdmissionError('AUTHORIZATION_EXPIRED')
    def consume(self,request):
        if self.used or canonical(request)!=canonical(self.body['request']):raise AdmissionError('AUTHORIZATION_REPLAY')
        self.used=True;self.active=True;return 'delegated-worker-lease'
    def check_result_binding(self,lease,snapshot):
        if not self.active or lease!='delegated-worker-lease' or snapshot!=self.snapshot:raise AdmissionError('LEASE_NOT_ACTIVE')
    def check_request_binding(self,lease,request):
        self.check_result_binding(lease,self.snapshot)
        if canonical(request)!=canonical(self.body['request']):raise AdmissionError('AUTHORIZATION_MISMATCH')
    def finish(self,lease,*,success,final_guards_verified):
        self.check_result_binding(lease,self.snapshot);self.active=False
        return success is True and final_guards_verified is True

def sign(body,key):
    return {'body':body,'mac':hmac.new(key,canonical(body),hashlib.sha256).hexdigest()}
