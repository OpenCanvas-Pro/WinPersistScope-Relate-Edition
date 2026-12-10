using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
namespace RelatePreview;
// Last receipt supplies path candidates only. Fresh Python preflight under these handles is mandatory.
internal sealed class ModelContentLease:IDisposable
{
    readonly List<SafeFileHandle> directories=new();
    readonly List<(string Path,string Hash,FileStream Stream,Info Identity)> files=new();
    readonly HashSet<string> directoryNames=new(StringComparer.OrdinalIgnoreCase);
    readonly int pid;readonly long created;readonly string image,store;readonly DateTimeOffset expires;
    bool disposed;
    const string ExeSha="9eaec399fd941073f8ddfbd56e0447f77fca5c006b26b8b1874a7fb12719b2a0";
    [StructLayout(LayoutKind.Sequential)] struct Time{public uint Low,High;public long Value=>((long)High<<32)|Low;}
    [StructLayout(LayoutKind.Sequential)] struct Info{public uint Attr;public Time Created,Access,Written;public uint Volume,High,Low,Links,IndexHigh,IndexLow;public ulong Index=>((ulong)IndexHigh<<32)|IndexLow;public long Bytes=>((long)High<<32)|Low;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetFileInformationByHandle(SafeFileHandle handle,out Info info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern uint GetDriveTypeW(string root);
    [DllImport("iphlpapi.dll",SetLastError=true)]static extern uint GetExtendedTcpTable(IntPtr table,ref int size,bool order,int family,int tableClass,uint reserved);
    static Info Information(SafeFileHandle h){if(h.IsInvalid||!GetFileInformationByHandle(h,out var i)||(i.Attr&0x400)!=0)throw new IOException("Model content lease is unavailable.");return i;}
    static string Normal(string path){if(!Path.IsPathFullyQualified(path)||path.StartsWith("\\")||path.Length<3||path[1]!=':'||path[2]!='\\'||path[2..].Contains(':')||path.Any(c=>c<32||c=='"')||GetDriveTypeW(Path.GetPathRoot(path)!)!=3)throw new IOException("Qualified local model files are required.");SafePath.NoLinks(path);return Path.GetFullPath(path);}
    ModelContentLease(JsonElement proof)
    {
        if(proof.GetProperty("contract").GetString()!="wps.m4.content-attested-portability/1"||proof.GetProperty("expiresAtEpoch").GetDouble()<=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()/1000d)throw new IOException("Refresh model verification before preparation.");
        var owner=proof.GetProperty("daemon");pid=owner.GetProperty("pid").GetInt32();created=owner.GetProperty("creationTime").GetInt64();image=Normal(owner.GetProperty("executable").GetString()!);store=Normal(proof.GetProperty("store").GetString()!);expires=DateTimeOffset.UtcNow.AddMinutes(10);
        var list=proof.GetProperty("files").EnumerateArray().ToArray();if(list.Length is <8 or >12)throw new IOException("Model verification closure is invalid.");
        try{foreach(var row in list){string path=Normal(row.GetProperty("path").GetString()!);if(!path.Equals(image,StringComparison.OrdinalIgnoreCase)&&!path.StartsWith(store+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("Model file is outside the qualified store.");HoldDirectories(Path.GetDirectoryName(path)!);var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);try{var identity=Information(stream.SafeFileHandle);var expected=row.GetProperty("identity");if(identity.Volume!=expected.GetProperty("volume").GetUInt32()||identity.Index!=expected.GetProperty("index").GetUInt64()||identity.Bytes!=row.GetProperty("bytes").GetInt64()||identity.Written.Value!=expected.GetProperty("written").GetInt64())throw new IOException("Model content changed; refresh verification.");files.Add((path,row.GetProperty("sha256").GetString()!,stream,identity));}catch{stream.Dispose();throw;}}ValidateCurrent();}catch{Dispose();throw;}
    }
    void HoldDirectories(string path){var chain=new Stack<string>();for(var d=new DirectoryInfo(path);d.Parent is not null;d=d.Parent)chain.Push(d.FullName);while(chain.Count>0){string d=chain.Pop();if(!directoryNames.Add(d))continue;var handle=CreateFileW(d,0x80,1,IntPtr.Zero,3,0x02200000,IntPtr.Zero);try{var info=Information(handle);if((info.Attr&0x10)==0)throw new IOException("Invalid model directory.");directories.Add(handle);}catch{handle.Dispose();throw;}}}
    internal static ModelContentLease Acquire(JsonElement diagnostic)=>new(diagnostic.GetProperty("attestation").GetProperty("portability"));
    static bool OwnsPort(int expected){IntPtr mem=IntPtr.Zero;try{int size=0;if(GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,3,0)!=122||size<4||size>4194304)return false;mem=Marshal.AllocHGlobal(size);if(GetExtendedTcpTable(mem,ref size,false,2,3,0)!=0)return false;int n=Marshal.ReadInt32(mem);if(n<0||4L+24L*n>size)return false;var owners=new HashSet<int>();for(int i=0;i<n;i++){IntPtr row=IntPtr.Add(mem,4+24*i);if(Marshal.ReadInt32(row)==2&&Marshal.ReadInt32(row,4)==0x0100007f&&((Marshal.ReadByte(row,8)<<8)|Marshal.ReadByte(row,9))==11434)owners.Add(Marshal.ReadInt32(row,20));}return owners.Count==1&&owners.Contains(expected);}finally{if(mem!=IntPtr.Zero)Marshal.FreeHGlobal(mem);}}
    internal void ValidateCurrent(){if(disposed||DateTimeOffset.UtcNow>=expires)throw new IOException("Model content lease expired.");using var process=Process.GetProcessById(pid);if(process.HasExited||process.StartTime.ToUniversalTime().ToFileTimeUtc()!=created||!string.Equals(process.MainModule?.FileName,image,StringComparison.OrdinalIgnoreCase)||!OwnsPort(pid)||BundledDatasetRegistry.Hash(image)!=ExeSha)throw new IOException("Qualified model service changed.");foreach(var f in files){var i=Information(f.Stream.SafeFileHandle);if(i.Volume!=f.Identity.Volume||i.Index!=f.Identity.Index||i.Bytes!=f.Identity.Bytes||i.Written.Value!=f.Identity.Written.Value)throw new IOException("Model content changed.");}foreach(var h in directories)_=Information(h);}
    internal void ValidateBinding(JsonElement diagnostic){ValidateCurrent();var p=diagnostic.GetProperty("attestation").GetProperty("portability");var owner=p.GetProperty("daemon");if(owner.GetProperty("pid").GetInt32()!=pid||owner.GetProperty("creationTime").GetInt64()!=created||!Normal(p.GetProperty("store").GetString()!).Equals(store,StringComparison.OrdinalIgnoreCase))throw new IOException("Fresh model binding changed.");var rows=p.GetProperty("files").EnumerateArray().ToArray();if(rows.Length!=files.Count)throw new IOException("Fresh model closure changed.");foreach(var f in files){var matches=rows.Where(r=>string.Equals(r.GetProperty("path").GetString(),f.Path,StringComparison.OrdinalIgnoreCase)).ToArray();if(matches.Length!=1||matches[0].GetProperty("sha256").GetString()!=f.Hash||matches[0].GetProperty("bytes").GetInt64()!=f.Identity.Bytes)throw new IOException("Fresh model content identity changed.");}}
    public void Dispose(){if(disposed)return;disposed=true;foreach(var f in files)f.Stream.Dispose();foreach(var h in Enumerable.Reverse(directories))h.Dispose();}
}
