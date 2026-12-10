"""NL-002 capability inspection only: never opens the active database."""
import importlib.util,importlib.metadata
from query_library import library
from nl_contract import need

def readiness():
 available=importlib.util.find_spec('relate') is not None
 try:version=importlib.metadata.version('relate-db')
 except importlib.metadata.PackageNotFoundError:version=None
 return {'moduleAvailable':available,'distributionVersion':version,'enabled':False,
 'reason':'NATIVE_LIFECYCLE_CUSTODY_NOT_QUALIFIED' if available else 'PYTHON_RELATE_MODULE_MISSING',
 'readOnly':'NOT_RUN','parameters':'NOT_RUN','explain':'NOT_RUN','queryType':'NOT_RUN','lockingCancellation':'NOT_RUN'}

def prepare(template_id,parameters):
 t=next((t for t in library() if t['templateId']==template_id),None)
 need(t is not None,'UNKNOWN_TEMPLATE')
 need(set(parameters)=={'subjectId'} and isinstance(parameters['subjectId'],str) and 0<len(parameters['subjectId'])<=128,'NATIVE_PARAMETER_CONTRACT')
 # Candidate cannot be executed until real Windows lifecycle/custody qualification.
 need(t['nativeCandidate']['enabled'] is True,'NATIVE_NOT_QUALIFIED')
 return t['nativeCandidate']['cypher'],dict(parameters)

def require_read_summary(summary):
 need(summary.query_type=='r','NATIVE_QUERY_NOT_READ')
 need(all(v==0 for v in summary.counters.values()),'NATIVE_WRITE_COUNTER')
