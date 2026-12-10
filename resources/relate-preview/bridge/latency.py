"""Advisory timing only: never an evidence or authorization contract."""
import time,math,statistics,datetime,contextlib
VERSION='wps.nl-latency/0.2'
FIELDS=('total_duration','load_duration','prompt_eval_duration','eval_duration','prompt_eval_count','eval_count')
def ollama(response):
 out={k:response.get(k) if type(response.get(k)) is int and response[k]>=0 else None for k in FIELDS}
 out['unavailable']=[k for k in FIELDS if out[k] is None]
 for prefix,count,duration in [('prompt','prompt_eval_count','prompt_eval_duration'),('generation','eval_count','eval_duration')]:
  out[prefix+'TokensPerSecond']=out[count]*1e9/out[duration] if out[count] is not None and out[duration] is not None and out[duration]>0 else None
 out['coldWarm']='NOT_OBSERVABLE'
 return out
class Trace:
 def __init__(self):
  self.start=time.perf_counter_ns();self.utc=datetime.datetime.now(datetime.timezone.utc).isoformat();self.stages={};self.model=None;self.model_attempted=False
 @contextlib.contextmanager
 def stage(self,name):
  start=time.perf_counter_ns()
  try:yield
  finally:self.stages[name]=self.stages.get(name,0)+time.perf_counter_ns()-start
 def data(self):
  return {'protocol':VERSION,'correlationUtc':self.utc,'durationUnit':'ns','elapsedNs':time.perf_counter_ns()-self.start,'stagesNs':dict(self.stages),'modelAttempted':self.model_attempted,'ollama':self.model or ollama({}),'interpreterStartupNs':None,'interpreterStartupStatus':'NOT_INSTRUMENTED'}
def stats(values):
 values=sorted(v for v in values if type(v) in (int,float) and math.isfinite(v) and v>=0)
 return {'n':len(values),'median':statistics.median(values) if values else None,'p95':values[math.ceil(.95*len(values))-1] if values else None,'maximum':max(values) if values else None,'p95Method':'nearest-rank ceil(0.95*n)','unit':'ns'}
def summarize(rows):
 stages=sorted({s for r in rows for s in r['stagesNs']})
 return {'protocol':VERSION,'total':stats([r['elapsedNs'] for r in rows]),'modelWall':stats([r.get('modelWallNs') for r in rows]),'applicationOverhead':stats([r.get('applicationOverheadNs') for r in rows]),'stages':{s:stats([r['stagesNs'][s] for r in rows if s in r['stagesNs']]) for s in stages},'slowest':[{'caseId':r['caseId'],'elapsedNs':r['elapsedNs']} for r in sorted(rows,key=lambda r:r['elapsedNs'],reverse=True)[:5]],'withoutGemma':[r['caseId'] for r in rows if r.get('deterministicWithoutModel') is True],'failuresOrCancellations':[{'caseId':r['caseId'],'decision':r['decision']} for r in rows if r['decision'] in ('TECHNICAL_FAILURE','NOT_RUN')],'ollamaDurations':{k:stats([r['ollama'].get(k) for r in rows]) for k in FIELDS if k.endswith('_duration')},'coldWarm':'NOT_OBSERVABLE','cases':rows}
