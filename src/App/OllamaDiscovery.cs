using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
namespace RelatePreview;

internal static class OllamaDiscovery
{
    internal static string? Resolve(string appBase,string? localAppData=null,string? searchPath=null)
    {
        var candidates=new List<string>{Path.Combine(appBase,"runtimes","ollama","ollama.exe"),Path.Combine(localAppData??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Ollama","ollama.exe")};
        candidates.AddRange((searchPath??Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator).Where(Path.IsPathFullyQualified).Select(p=>Path.Combine(p,"ollama.exe")));
        foreach(string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if(!File.Exists(candidate))continue;
            SafePath.NoLinks(candidate);return Path.GetFullPath(candidate);
        }
        return null;
    }
    internal sealed record InstallationResult(string State,string Detail);
    internal static InstallationResult InspectInstallation(string appBase,string? localAppData=null,string? searchPath=null)
    {
        try
        {
            var candidates=new[]{Path.Combine(appBase,"runtimes","ollama","ollama.exe"),Path.Combine(localAppData??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Ollama","ollama.exe")}
                .Concat((searchPath??Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator).Where(Path.IsPathFullyQualified).Select(p=>Path.Combine(p,"ollama.exe")));
            return InspectCandidates(candidates,File.GetAttributes);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException)
        {return new("UNKNOWN","Installation discovery could not complete: "+e.GetType().Name+".");}
    }
    // The scope deliberately matches Resolve: app runtimes, current-user Programs/Ollama,
    // and fully qualified PATH entries. No registry/all-disk search or network access.
    internal static InstallationResult InspectCandidates(IEnumerable<string> candidates,Func<string,FileAttributes> attributes)
    {
        bool uncertain=false;int count=0;
        foreach(string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            count++;
            try
            {
                if(!Path.IsPathFullyQualified(candidate))throw new IOException("Non-absolute discovery candidate.");
                string at=Path.GetPathRoot(candidate)!;var parts=candidate[at.Length..].Split(Path.DirectorySeparatorChar,StringSplitOptions.RemoveEmptyEntries);
                for(int i=0;i<parts.Length;i++)
                {
                    at=Path.Combine(at,parts[i]);var flags=attributes(at);
                    if((flags&FileAttributes.ReparsePoint)!=0)throw new IOException("Unresolved linked discovery location.");
                    bool directory=(flags&FileAttributes.Directory)!=0;
                    if(directory!=(i<parts.Length-1))throw new IOException("Unexpected discovery path type.");
                }
                return new("PRESENT","An executable was found within the documented discovery scope; version and API verification remain separate.");
            }
            catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException){uncertain=true;}
        }
        return new(uncertain||count==0?"UNKNOWN":"ABSENT",uncertain||count==0?"Installation discovery is incomplete. Review access and configured locations; absence is not established.":"No executable found in app runtimes/ollama, current-user Programs/Ollama, or fully qualified PATH entries. Other installation locations were not searched.");
    }
    [DllImport("iphlpapi.dll",SetLastError=true)] static extern uint GetExtendedTcpTable(IntPtr table,ref int size,bool order,int family,int tableClass,uint reserved);
    // Windows TCP_OWNER_PID_LISTENER: bind IPv4 loopback port 11434 to the actual process image.
    internal static bool ListenerMatches(string executable,string expectedSha256)
    {
        IntPtr memory=IntPtr.Zero;
        try
        {
            int size=0;if(GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,3,0)!=122||size<4||size>4*1024*1024)return false;
            memory=Marshal.AllocHGlobal(size);if(GetExtendedTcpTable(memory,ref size,false,2,3,0)!=0)return false;
            int count=Marshal.ReadInt32(memory);if(count<0||4L+count*24L>size)return false;
            var owners=new HashSet<int>();
            for(int i=0;i<count;i++)
            {
                IntPtr row=IntPtr.Add(memory,4+i*24);int state=Marshal.ReadInt32(row),address=Marshal.ReadInt32(row,4);
                int port=(Marshal.ReadByte(row,8)<<8)|Marshal.ReadByte(row,9);
                if(state==2&&port==11434&&(address==0||address==0x0100007f))owners.Add(Marshal.ReadInt32(row,20));
            }
            if(owners.Count!=1)return false;
            using var process=Process.GetProcessById(owners.Single());string? image=process.MainModule?.FileName;
            if(image is null)return false;SafePath.NoLinks(image);SafePath.NoLinks(executable);
            return Path.GetFullPath(image).Equals(Path.GetFullPath(executable),StringComparison.OrdinalIgnoreCase)&&Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(image))).Equals(expectedSha256,StringComparison.OrdinalIgnoreCase);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException or ArgumentException){return false;}
        finally{if(memory!=IntPtr.Zero)Marshal.FreeHGlobal(memory);}
    }
}
