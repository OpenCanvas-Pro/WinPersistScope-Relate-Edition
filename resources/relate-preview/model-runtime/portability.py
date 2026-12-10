"""DQ001 M4 portability/1: content-attested locations; no persisted admission authority."""
import atexit,ctypes,hashlib,json,ntpath,os,pathlib,re,secrets,time
from ctypes import wintypes as W
CONTRACT='wps.m4.content-attested-portability/1'
MODEL='gemma4:e4b-it-q4_K_M'
DIGEST='dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c'
EXE_SHA='9eaec399fd941073f8ddfbd56e0447f77fca5c006b26b8b1874a7fb12719b2a0'
STORED_SHA='df5980f196b410171c6c71f2b2b18c7a07f07656bf783a4dfeeac15c5fbd531b'
REGISTRY_RAW=b'{"schemaVersion":2,"mediaType":"application/vnd.docker.distribution.manifest.v2+json","config":{"mediaType":"application/vnd.docker.container.image.v1+json","digest":"sha256:7ca1ae564b24fefd47da34cc579b906b75024860ed4e5bfbfa6d6cbd9777cee5","size":241},"layers":[{"mediaType":"application/vnd.ollama.image.model","digest":"sha256:370c2879f17648d337b0ab4e208fdce348e24d1060064e93d7645daafd56d39c","size":5493439296,"from":"gemma4-validation-20260929:e4b-imatrix-attention-q6-q8-draft2"},{"mediaType":"application/vnd.ollama.image.projector","digest":"sha256:4cb21b935cd7e79daed76f3154e82f2f160ad7a9d8d22cb5f14c7b93d5fb38ba","size":991552256,"from":"gemma4-validation-20260929:e4b-imatrix-attention-q6-q8-draft2"},{"mediaType":"application/vnd.ollama.image.draft","digest":"sha256:05612e54110f8f68bade01dfcc546cdc6914d11dde0b650a65f263f0f87bbbd2","size":98653280,"from":"gemma4-validation-20260929:e4b-imatrix-attention-q6-q8-draft2"},{"mediaType":"application/vnd.ollama.image.template","digest":"sha256:b507b9c2f6ca642bffcd06665ea7c91f235fd32daeefdf875a0f938db05fb315","size":13,"from":"gemma4-validation-20260929:e4b-imatrix-attention-q6-q8-draft2"},{"mediaType":"application/vnd.ollama.image.license","digest":"sha256:7339fa418c9ad3e8e12e74ad0fd26a9cc4be8703f9c110728a992b193be85cb2","size":11355,"from":"gemma4-validation-20260929:e4b-imatrix-attention-q6-q8-draft2"},{"mediaType":"application/vnd.ollama.image.params","digest":"sha256:2365fbb6d97bf654fdda0353b7505baa2254c662122cff0f153e4b47e6220ded","size":64}],"runner":"llamacpp","format":"gguf"}'
ROLE_TYPES=('application/vnd.ollama.image.model','application/vnd.ollama.image.draft','application/vnd.ollama.image.projector')
class PortabilityStop(ValueError):pass
def need(ok,code):
 if not ok:raise PortabilityStop(code)
def sha(raw):return hashlib.sha256(raw).hexdigest()
def safe_path(value):
 need(isinstance(value,str) and bool(value) and not any(ord(c)<32 or c in '\"' for c in value),'PORTABILITY_PATH_INVALID')
 need(re.match(r'^[A-Za-z]:[\\/]',value) is not None and ':' not in value[2:] and not value.startswith(('\\\\','//')),'PORTABILITY_PATH_NOT_LOCAL_ABSOLUTE')
 need(all(p not in ('.','..') for p in re.split(r'[\\/]',value[3:])),'PORTABILITY_PATH_TRAVERSAL')
 p=pathlib.Path(ntpath.normpath(value));need(p.is_absolute(),'PORTABILITY_PATH_INVALID')
 for part in (p,*p.parents):
  if part.exists() or part.is_symlink() or part.is_junction():need(not part.is_symlink() and not part.is_junction() and not (getattr(part.lstat(),'st_file_attributes',0)&0x400),'PORTABILITY_REPARSE_POINT')
 return p
class FileInfo(ctypes.Structure):
 _fields_=[('attributes',W.DWORD),('created',W.FILETIME),('accessed',W.FILETIME),('written',W.FILETIME),('volume',W.DWORD),('high',W.DWORD),('low',W.DWORD),('links',W.DWORD),('indexHigh',W.DWORD),('indexLow',W.DWORD)]
def native():
 need(os.name=='nt','PORTABILITY_WINDOWS_REQUIRED');k=ctypes.WinDLL('kernel32',use_last_error=True)
 k.CreateFileW.argtypes=[W.LPCWSTR,W.DWORD,W.DWORD,W.LPVOID,W.DWORD,W.DWORD,W.HANDLE];k.CreateFileW.restype=W.HANDLE
 k.CloseHandle.argtypes=[W.HANDLE];k.CloseHandle.restype=W.BOOL
 k.GetFileInformationByHandle.argtypes=[W.HANDLE,ctypes.POINTER(FileInfo)];k.GetFileInformationByHandle.restype=W.BOOL
 k.GetDriveTypeW.argtypes=[W.LPCWSTR];k.GetDriveTypeW.restype=W.UINT
 return k
def information(k,h):
 v=FileInfo();need(k.GetFileInformationByHandle(h,ctypes.byref(v)),'PORTABILITY_FILE_INFORMATION_FAILED');need(not v.attributes&0x400,'PORTABILITY_REPARSE_POINT')
 return dict(volume=v.volume,index=(v.indexHigh<<32)|v.indexLow,bytes=(v.high<<32)|v.low,written=(v.written.dwHighDateTime<<32)|v.written.dwLowDateTime,attributes=v.attributes)
class Lease:
 """Windows sharing denies all writes/deletes; directory handles deny path swaps."""
 def __init__(self):self.k=native();self.directories={};self.files={};self.closed=False;self.created=time.monotonic();self.nonce=secrets.token_hex(16)
 def directory(self,p):
  p=safe_path(str(p));need(self.k.GetDriveTypeW(p.anchor)==3,'PORTABILITY_DRIVE_NOT_FIXED_LOCAL')
  for part in reversed((p,*p.parents)):
   if part==pathlib.Path(part.anchor):continue
   key=str(part).casefold()
   if key in self.directories:continue
   h=self.k.CreateFileW(str(part),0x80,1,None,3,0x02200000,None)
   need(h not in (None,ctypes.c_void_p(-1).value),'PORTABILITY_DIRECTORY_LEASE_FAILED')
   try:info=information(self.k,h);need(info['attributes']&0x10,'PORTABILITY_NOT_DIRECTORY');self.directories[key]=(h,info)
   except BaseException:self.k.CloseHandle(h);raise
 def file(self,p,expected,size=None):
  import msvcrt
  self.valid();p=safe_path(str(p));self.directory(p.parent);key=str(p).casefold()
  if key in self.files:
   item=self.files[key];need(item['sha256']==expected and (size is None or item['info']['bytes']==size),'PORTABILITY_ROLE_OR_SIZE_MISMATCH');return item
  h=self.k.CreateFileW(str(p),0x80000000,1,None,3,0x08200000,None)
  need(h not in (None,ctypes.c_void_p(-1).value),'PORTABILITY_FILE_LEASE_FAILED')
  stream=None
  try:
   before=information(self.k,h);need(not before['attributes']&0x10,'PORTABILITY_NOT_FILE');need(size is None or before['bytes']==size,'PORTABILITY_BLOB_SIZE_MISMATCH')
   fd=msvcrt.open_osfhandle(h,os.O_RDONLY|os.O_BINARY);h=None;stream=os.fdopen(fd,'rb');hasher=hashlib.sha256()
   while chunk:=stream.read(1048576):hasher.update(chunk)
   actual=hasher.hexdigest();need(actual==expected,'PORTABILITY_BLOB_SHA256_MISMATCH');current=information(self.k,msvcrt.get_osfhandle(stream.fileno()));need(current==before,'PORTABILITY_FILE_CHANGED_DURING_ATTESTATION')
   item=dict(path=str(p),sha256=actual,info=before,stream=stream);self.files[key]=item;return item
  except BaseException:
   if stream is not None:stream.close()
   elif h is not None:self.k.CloseHandle(h)
   raise
 def valid(self):
  import msvcrt
  need(not self.closed and time.monotonic()-self.created<600,'PORTABILITY_LEASE_STALE_OR_CLOSED')
  for h,info in self.directories.values():
   current=information(self.k,h);need((current['volume'],current['index'])==(info['volume'],info['index']),'PORTABILITY_DIRECTORY_CHANGED')
  for item in self.files.values():need(information(self.k,msvcrt.get_osfhandle(item['stream'].fileno()))==item['info'],'PORTABILITY_FILE_CHANGED')
 def records(self):return [dict(path=x['path'],sha256=x['sha256'],bytes=x['info']['bytes'],identity=x['info']) for x in self.files.values()]
 def close(self):
  if self.closed:return
  self.closed=True
  for x in self.files.values():x['stream'].close()
  for h,_ in reversed(list(self.directories.values())):self.k.CloseHandle(h)
 def __del__(self):
  try:self.close()
  except Exception:pass

def daemon():
 """Current SID + unique documented IPv4 owner + exact image + creation identity."""
 k=native();ip=ctypes.WinDLL('iphlpapi',use_last_error=True);adv=ctypes.WinDLL('advapi32',use_last_error=True)
 ip.GetExtendedTcpTable.argtypes=[W.LPVOID,ctypes.POINTER(W.DWORD),W.BOOL,W.ULONG,W.ULONG,W.ULONG];ip.GetExtendedTcpTable.restype=W.DWORD
 size=W.DWORD();need(ip.GetExtendedTcpTable(None,ctypes.byref(size),False,2,3,0)==122 and 4<=size.value<4194304,'PORTABILITY_TCP_TABLE_FAILED');buf=ctypes.create_string_buffer(size.value);need(ip.GetExtendedTcpTable(buf,ctypes.byref(size),False,2,3,0)==0,'PORTABILITY_TCP_TABLE_FAILED')
 import struct
 count=struct.unpack_from('<I',buf)[0];need(4+24*count<=size.value,'PORTABILITY_TCP_TABLE_INVALID');owners=set()
 for i in range(count):
  state,address,port,_,_,pid=struct.unpack_from('<6I',buf,4+24*i);port=((port&255)<<8)|((port>>8)&255)
  if state==2 and address==0x0100007f and port==11434:owners.add(pid)
 need(len(owners)==1,'PORTABILITY_DAEMON_LISTENER_AMBIGUOUS');pid=owners.pop()
 k.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];k.OpenProcess.restype=W.HANDLE
 k.QueryFullProcessImageNameW.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,ctypes.POINTER(W.DWORD)];k.QueryFullProcessImageNameW.restype=W.BOOL
 k.GetProcessTimes.argtypes=[W.HANDLE,ctypes.POINTER(W.FILETIME),ctypes.POINTER(W.FILETIME),ctypes.POINTER(W.FILETIME),ctypes.POINTER(W.FILETIME)];k.GetProcessTimes.restype=W.BOOL
 adv.OpenProcessToken.argtypes=[W.HANDLE,W.DWORD,ctypes.POINTER(W.HANDLE)];adv.OpenProcessToken.restype=W.BOOL
 adv.GetTokenInformation.argtypes=[W.HANDLE,ctypes.c_int,W.LPVOID,W.DWORD,ctypes.POINTER(W.DWORD)];adv.GetTokenInformation.restype=W.BOOL
 adv.ConvertSidToStringSidW.argtypes=[W.LPVOID,ctypes.POINTER(W.LPWSTR)];adv.ConvertSidToStringSidW.restype=W.BOOL
 k.LocalFree.argtypes=[W.LPVOID];k.LocalFree.restype=W.LPVOID
 def sid(process):
  token=W.HANDLE();need(adv.OpenProcessToken(process,8,ctypes.byref(token)),'PORTABILITY_OWNER_UNAVAILABLE')
  try:
   length=W.DWORD();adv.GetTokenInformation(token,1,None,0,ctypes.byref(length));need(0<length.value<65536,'PORTABILITY_OWNER_UNAVAILABLE');data=ctypes.create_string_buffer(length.value);need(adv.GetTokenInformation(token,1,data,length,ctypes.byref(length)),'PORTABILITY_OWNER_UNAVAILABLE');ptr=ctypes.cast(data,ctypes.POINTER(W.LPVOID))[0];text=W.LPWSTR();need(adv.ConvertSidToStringSidW(ptr,ctypes.byref(text)),'PORTABILITY_OWNER_UNAVAILABLE')
   try:return text.value
   finally:k.LocalFree(ctypes.cast(text,W.LPVOID))
  finally:k.CloseHandle(token)
 h=k.OpenProcess(0x1000,False,pid);need(bool(h),'PORTABILITY_DAEMON_UNAVAILABLE')
 try:
  owner=sid(h);need(owner==sid(W.HANDLE(-1)),'PORTABILITY_DAEMON_OWNER_MISMATCH');path=ctypes.create_unicode_buffer(32768);length=W.DWORD(len(path));need(k.QueryFullProcessImageNameW(h,0,path,ctypes.byref(length)),'PORTABILITY_DAEMON_IMAGE_UNAVAILABLE');p=safe_path(path.value);need(p.name.casefold()=='ollama.exe','PORTABILITY_DAEMON_IMAGE_MISMATCH')
  created=W.FILETIME();exit=W.FILETIME();kernel=W.FILETIME();user=W.FILETIME();need(k.GetProcessTimes(h,ctypes.byref(created),ctypes.byref(exit),ctypes.byref(kernel),ctypes.byref(user)),'PORTABILITY_DAEMON_IDENTITY_UNAVAILABLE');need(sha(p.read_bytes())==EXE_SHA,'PORTABILITY_DAEMON_EXE_CHANGED')
  return dict(pid=pid,creationTime=(created.dwHighDateTime<<32)|created.dwLowDateTime,sid=owner,executable=str(p),sha256=EXE_SHA)
 finally:k.CloseHandle(h)

def paths(raw,historical,profile):
 delimiter='LICENSE """';need(raw.count(delimiter)==historical.count(delimiter)==1,'PORTABILITY_LICENSE_BOUNDARY')
 old=historical.partition(delimiter)[0].splitlines(keepends=True);new=raw.partition(delimiter)[0].splitlines(keepends=True);need(len(old)==len(new),'PORTABILITY_HEADER_LENGTH')
 positions=[i for i,x in enumerate(old) if x.startswith(('FROM ','DRAFT '))];observed=[i for i,x in enumerate(new) if x.startswith(('FROM ','DRAFT '))];need(positions==observed and len(positions)==3,'PORTABILITY_DIRECTIVE_ORDER_OR_COUNT')
 refs={x['mediaType']:x for x in profile['layers']};result=[]
 for i,kind,keyword in zip(positions,ROLE_TYPES,('FROM','DRAFT','FROM')):
  prefix=keyword+' ';a=old[i];b=new[i];need(a.startswith(prefix) and b.startswith(prefix) and a.endswith('\n') and b.endswith('\n'),'PORTABILITY_DIRECTIVE_KEYWORD_OR_EOL');eol='\r\n' if a.endswith('\r\n') else '\n';need(b.endswith(eol) and (b.endswith('\r\n')==(eol=='\r\n')),'PORTABILITY_DIRECTIVE_EOL')
  expected=refs[kind];name=expected['digest'].replace(':','-');original=ntpath.normpath(a[len(prefix):-len(eol)]);actual=safe_path(b[len(prefix):-len(eol)]);need(ntpath.basename(original)==name and actual.name==name,'PORTABILITY_BLOB_ROLE_SUBSTITUTION');need(actual.parent.name.casefold()=='blobs','PORTABILITY_STORE_LAYOUT');result.append(dict(index=i,keyword=keyword,role=kind,path=actual,originalPath=a[len(prefix):-len(eol)],digest=expected['digest'],bytes=expected['size']))
 roots={str(x['path'].parent.parent).casefold() for x in result};need(len(roots)==1,'PORTABILITY_PATH_OUTSIDE_QUALIFIED_STORE');return result,new
class Runtime:
 def __init__(self,raw,historical):self.raw=raw;self.historical=historical;self.owner=daemon();self.lease=Lease();self.admitted=False;self.proof=None;atexit.register(self.close)
 def __getattr__(self,name):return getattr(self.raw,name)
 def current(self):self.lease.valid();need(daemon()==self.owner,'PORTABILITY_DAEMON_IDENTITY_CHANGED')
 def digest(self,tag):
  need(tag==MODEL,'PORTABILITY_MODEL_ROLE_CHANGED');self.current();value=self.raw.digest(tag);self.current();return value
 def endpoint(self,path,*args,**kwargs):
  self.current();need(path!='/api/chat' or self.admitted,'PORTABILITY_NOT_ADMITTED_FOR_MODEL_USE')
  if path=='/api/chat':
   body=args[0] if args else kwargs.get('data');need(isinstance(body,dict) and body.get('model')==MODEL,'PORTABILITY_MODEL_ROLE_CHANGED')
  value=self.raw.endpoint(path,*args,**kwargs);self.current()
  if path=='/api/show':return self.attest(value)
  return value
 def attest(self,live):
  need(isinstance(live,dict) and isinstance(live.get('modelfile'),str),'PORTABILITY_MODELFILE_MISSING');need(sha(REGISTRY_RAW)==DIGEST,'PORTABILITY_REGISTRY_PROFILE_CHANGED');profile=json.loads(REGISTRY_RAW);refs,lines=paths(live['modelfile'],self.historical['modelfile'],profile);store=refs[0]['path'].parent.parent
  need(self.proof is None or str(store).casefold()==self.proof['store'].casefold(),'PORTABILITY_STORE_CHANGED')
  self.lease.file(self.owner['executable'],EXE_SHA);manifest=store/'manifests/registry.ollama.ai/library/gemma4/e4b-it-q4_K_M';self.lease.directory(manifest.parent)
  # Read under a write/delete-denying handle, then bind its exact raw identity.
  size=manifest.stat().st_size;need(size in (len(REGISTRY_RAW),1716),'PORTABILITY_STORAGE_MANIFEST_SIZE');expected= DIGEST if size==len(REGISTRY_RAW) else STORED_SHA;item=self.lease.file(manifest,expected,size);item['stream'].seek(0);raw=item['stream'].read();local=json.loads(raw)
  need(local['config']==profile['config'] and local['layers'][:6]==profile['layers'],'PORTABILITY_ORIGINAL_DESCRIPTORS_CHANGED');need(len(local['layers']) in (6,7),'PORTABILITY_UNEXPECTED_LAYER')
  if len(local['layers'])==7:need(local['layers'][6]==dict(mediaType='application/vnd.docker.distribution.manifest.v2+json',digest='sha256:'+DIGEST,size=len(REGISTRY_RAW)),'PORTABILITY_ADDITIONAL_LAYER_CHANGED')
  for ref in [local['config']]+local['layers']:
   digest=ref['digest'];need(re.fullmatch('sha256:[0-9a-f]{64}',digest) is not None,'PORTABILITY_BLOB_DIGEST_INVALID');self.lease.file(store/'blobs'/digest.replace(':','-'),digest[7:],ref['size'])
  self.current();attested=list(lines)
  for ref in refs:
   actual=self.lease.files[str(ref['path']).casefold()];need(actual['sha256']==ref['digest'][7:] and actual['info']['bytes']==ref['bytes'],'PORTABILITY_BLOB_ROLE_MISMATCH');line=attested[ref['index']];eol='\r\n' if line.endswith('\r\n') else '\n';attested[ref['index']]=ref['keyword']+' '+ref['originalPath']+eol
  adjusted=dict(live);adjusted['modelfile']=''.join(attested)+live['modelfile'].partition('LICENSE """')[1]+live['modelfile'].partition('LICENSE """')[2]
  self.proof=dict(contract=CONTRACT,leaseId=self.lease.nonce,verifiedAtEpoch=time.time(),expiresAtEpoch=time.time()+600,daemon=self.owner,store=str(store),files=self.lease.records(),rawRegistryManifest=REGISTRY_RAW.decode('utf-8'),rawStoredManifest=raw.decode('utf-8'),registryManifestSha256=DIGEST,storedManifestSha256=sha(raw),originalModelfile=self.historical['modelfile'],observedModelfile=live['modelfile'],observedRawModelfileSha256=sha(live['modelfile'].encode()),pathEquivalenceApplied=live['modelfile']!=adjusted['modelfile'],paths=[dict(role=x['role'],directive=x['keyword'],original=x['originalPath'],observed=str(x['path']),digest=x['digest'],bytes=x['bytes']) for x in refs],liveHandlesRequired=True,persistedReceiptIsNotAuthority=True)
  return adjusted
 def close(self):self.admitted=False;self.lease.close()
def locked_runtime(lib,fallback,file):
 historical=lib.load(file)['models']['M4']['show'];runtime=Runtime(lib,historical)
 try:
  lock,att=fallback.locked_m4_runtime(runtime,file);runtime.current();need(runtime.proof is not None,'PORTABILITY_ATTESTATION_MISSING');att['comparisonInputModelfileSha256']=att['rawModelfileSha256'];att['rawModelfileSha256']=runtime.proof['observedRawModelfileSha256'];att['portability']=runtime.proof;runtime.admitted=True;return runtime,lock,att
 except BaseException:runtime.close();raise
