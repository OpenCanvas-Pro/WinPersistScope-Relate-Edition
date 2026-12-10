"""Windows Job Object lifecycle for a controlled stdin-gated Python worker."""
import ctypes,os,subprocess,threading,time
from ctypes import wintypes as W

class Job:
    def __init__(self):
        if os.name!='nt':raise OSError('WINDOWS_REQUIRED')
        self.k=ctypes.WinDLL('kernel32',use_last_error=True)
        self.k.CreateJobObjectW.argtypes=[W.LPVOID,W.LPCWSTR];self.k.CreateJobObjectW.restype=W.HANDLE
        self.k.SetInformationJobObject.argtypes=[W.HANDLE,ctypes.c_int,W.LPVOID,W.DWORD]
        self.k.AssignProcessToJobObject.argtypes=[W.HANDLE,W.HANDLE]
        self.k.OpenProcess.argtypes=[W.DWORD,W.BOOL,W.DWORD];self.k.OpenProcess.restype=W.HANDLE
        self.k.CloseHandle.argtypes=[W.HANDLE]
        self.k.TerminateJobObject.argtypes=[W.HANDLE,W.UINT]
        self.k.QueryInformationJobObject.argtypes=[W.HANDLE,ctypes.c_int,W.LPVOID,W.DWORD,W.LPVOID]
        class Basic(ctypes.Structure):
            _fields_=[('ProcessTime',ctypes.c_longlong),('JobTime',ctypes.c_longlong),('Flags',W.DWORD),
                      ('MinWorking',ctypes.c_size_t),('MaxWorking',ctypes.c_size_t),('ActiveLimit',W.DWORD),
                      ('Affinity',ctypes.c_size_t),('Priority',W.DWORD),('Scheduling',W.DWORD)]
        class IO(ctypes.Structure):_fields_=[('counts',ctypes.c_ulonglong*6)]
        class Extended(ctypes.Structure):_fields_=[('Basic',Basic),('IO',IO),('Memory',ctypes.c_size_t*4)]
        self.total=0
        self.handle=self.k.CreateJobObjectW(None,None)
        if not self.handle:raise ctypes.WinError(ctypes.get_last_error())
        limits=Extended();limits.Basic.Flags=0x2000
        if not self.k.SetInformationJobObject(self.handle,9,ctypes.byref(limits),ctypes.sizeof(limits)):
            self.close();raise ctypes.WinError(ctypes.get_last_error())
    def attach(self,pid):
        process=self.k.OpenProcess(0x0100|0x0001|0x1000,False,pid)
        if not process:raise ctypes.WinError(ctypes.get_last_error())
        try:
            if not self.k.AssignProcessToJobObject(self.handle,process):raise ctypes.WinError(ctypes.get_last_error())
        finally:self.k.CloseHandle(process)
    def active(self):
        class Accounting(ctypes.Structure):_fields_=[('Times',ctypes.c_longlong*4),('Faults',W.DWORD),('Total',W.DWORD),('Active',W.DWORD),('Terminated',W.DWORD)]
        info=Accounting()
        if not self.k.QueryInformationJobObject(self.handle,1,ctypes.byref(info),ctypes.sizeof(info),None):raise ctypes.WinError(ctypes.get_last_error())
        self.total=info.Total
        return info.Active
    def images(self):
        class Pids(ctypes.Structure):_fields_=[('assigned',W.DWORD),('count',W.DWORD),('pids',ctypes.c_size_t*64)]
        info=Pids();images=[]
        if not self.k.QueryInformationJobObject(self.handle,3,ctypes.byref(info),ctypes.sizeof(info),None):return images
        query=self.k.QueryFullProcessImageNameW;query.argtypes=[W.HANDLE,W.DWORD,W.LPWSTR,ctypes.POINTER(W.DWORD)]
        for pid in info.pids[:min(info.count,64)]:
            handle=self.k.OpenProcess(0x1000,False,pid)
            if handle:
                try:
                    size=W.DWORD(32768);buffer=ctypes.create_unicode_buffer(32768)
                    if query(handle,0,buffer,ctypes.byref(size)):images.append(os.path.basename(buffer.value).lower())
                finally:self.k.CloseHandle(handle)
        return images
    def terminate(self):
        if not self.k.TerminateJobObject(self.handle,1):raise ctypes.WinError(ctypes.get_last_error())
    def close(self):
        if self.handle:self.k.CloseHandle(self.handle);self.handle=None

def run(command,data,*,env=None,cwd=None,deadline_seconds=480,cancel=None,stdout_limit=1048576,stderr_limit=65536):
    if len(data)>65536:raise ValueError('REQUEST_OVER_LIMIT')
    job=Job();process=None;output=[bytearray(),bytearray()];overflow=threading.Event();threads=[]
    def read(pipe,index,limit):
        while True:
            chunk=pipe.read(4096)
            if not chunk:break
            remaining=max(0,limit-len(output[index]));output[index].extend(chunk[:remaining])
            if len(chunk)>remaining:overflow.set()
    started=time.monotonic();reason=None;confirmed=False;images=set()
    try:
        process=subprocess.Popen(command,stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,
                                 shell=False,env=env,cwd=cwd,creationflags=0x08000000)
        # Trusted worker must not spawn until it receives its request. Attach
        # BEFORE sending stdin; no suspended-thread or shell bootstrap is used.
        job.attach(process.pid)
        for index,(pipe,limit) in enumerate([(process.stdout,stdout_limit),(process.stderr,stderr_limit)]):
            t=threading.Thread(target=read,args=(pipe,index,limit),daemon=True);threads.append(t);t.start()
        def write():
            try:process.stdin.write(data);process.stdin.close()
            except (BrokenPipeError,OSError):pass
        writer=threading.Thread(target=write,daemon=True);threads.append(writer);writer.start()
        while True:
            images.update(job.images())
            if overflow.is_set():reason='OUTPUT_OVER_LIMIT';break
            if cancel is not None and cancel.is_set():reason='USER_CANCELLED';break
            if time.monotonic()-started>=deadline_seconds:reason='DEADLINE_EXCEEDED';break
            if process.poll() is not None:
                # Allow bounded orderly console cleanup (conhost is also in the job).
                end=min(time.monotonic()+.25,started+deadline_seconds)
                while job.active()>0 and time.monotonic()<end:time.sleep(.01)
                if job.active()>0:reason='DESCENDANTS_AFTER_PARENT_EXIT'
                break
            time.sleep(.015)
        if reason:job.terminate()
        end=time.monotonic()+5
        while job.active() and time.monotonic()<end:time.sleep(.02)
        confirmed=job.active()==0
        if confirmed:process.wait(timeout=2)
        for t in threads:t.join(timeout=2)
        if any(t.is_alive() for t in threads):confirmed=False
        if overflow.is_set() and reason is None:reason='OUTPUT_OVER_LIMIT'
        return {'exitCode':process.returncode,'reason':reason,'stopConfirmed':confirmed,
                'remainingJobProcesses':job.active(),'totalJobProcesses':job.total,'observedProcessImages':sorted(images),'stdout':bytes(output[0]),'stderr':bytes(output[1]),
                'elapsedSeconds':round(time.monotonic()-started,3)}
    finally:
        job.close()
        if process is not None:
            for pipe in (process.stdin,process.stdout,process.stderr):
                try:pipe.close()
                except OSError:pass
