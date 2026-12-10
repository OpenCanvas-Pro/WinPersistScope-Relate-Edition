using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

public sealed record DependencyReadiness(string Id,string Title,string Required,string Observed,string State,string Explanation)
{
    public string InstallationDiscovery {get;init;}="UNKNOWN";
    public string DiscoveryDetail {get;init;}="Installation discovery not established.";
    public string LocalApiObservation {get;init;}="NOT_CHECKED";
}
public sealed record ReadinessObservation(DateTimeOffset CheckedAt,DependencyReadiness[] Dependencies)
{
    public bool Ready=>Dependencies.All(d=>d.State=="READY");
}
public sealed record VersionObservation(bool Installed,int ExitCode,string Text,string? Executable,string? Sha256)
{
    public string InstallationDiscovery {get;init;}="UNKNOWN";
    public string DiscoveryDetail {get;init;}="Installation discovery not established.";
}
public interface IReadinessPlatform
{
    Task<VersionObservation> Version(string executable,string[] arguments);
    Task<string?> Metadata(string endpoint);
    bool IsServerProcessPresent();
    bool StartServer(string executable,string sha256);
    Task Delay();
    Task<bool?> ServerMatches(string executable,string sha256)=>Task.FromResult<bool?>(null);
}
// Observation only. No snapshot admission, authorization, model generation or installer endpoints.
public sealed class EnvironmentReadiness
{
    public const string Model="gemma4:e4b-it-q4_K_M";
    public const string Digest="dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c";
    readonly IReadinessPlatform platform;
    VersionObservation? installedOllama;
    public VersionObservation? ObservedOllama=>installedOllama;
    bool starting;
    public EnvironmentReadiness(IReadinessPlatform platform)=>this.platform=platform;
    static DependencyReadiness Row(string id,string title,string required,VersionObservation v,string expected)
    {
        string state=!v.Installed?"NOT_INSTALLED":v.ExitCode!=0?"CHECK_FAILED":Regex.IsMatch(v.Text,@"(?<![0-9.])"+Regex.Escape(expected)+@"(?![0-9.])")?"READY":"VERSION_INCOMPATIBLE";
        return new(id,title,required,v.Text,state,state=="READY"?"Compatible version observed.":state=="NOT_INSTALLED"?"Required runtime was not found.":"Review the observed runtime and required version.");
    }
    public async Task<ReadinessObservation> Check(string python,string? workspacePython=null)
    {
        const string interpreterIdentity="import sys; print(\"Python \"+sys.version.split()[0]); print(\"Interpreter: \"+sys.executable)";
        var args=Path.GetFileNameWithoutExtension(python).Equals("py",StringComparison.OrdinalIgnoreCase)?new[]{"-3.13","-B","-c",interpreterIdentity}:new[]{"-B","-c",interpreterIdentity};
        var py=await platform.Version(python,args);
        var workspace=workspacePython is null?null:await platform.Version(workspacePython,new[]{"-B","-c",interpreterIdentity});
        var relate=await platform.Version("relate.exe",new[]{"--version"});
        var ollama=await platform.Version("ollama.exe",new[]{"--version"});installedOllama=ollama;
        var p=Row("python","Python — SMITH Runtime","3.13.0 · SMITH operational interpreter",py,"3.13.0");
        var r=Row("relate","Relate Database Engine","1.2.0",relate,"1.2.0");
        if(r.State=="READY"&&!relate.Text.Split('\n')[0].Trim().Equals("Relate v1.2.0",StringComparison.Ordinal))r=r with{State="VERSION_INCOMPATIBLE"};
        var o=Row("ollama","Ollama Runtime","0.40.2 · local API",ollama,"0.40.2") with {InstallationDiscovery=ollama.InstallationDiscovery,DiscoveryDetail=ollama.DiscoveryDetail};
        if(workspacePython is not null&&o.State=="READY"&&!Regex.IsMatch(ollama.Text,@"(?im)^ollama version is 0\.40\.2\s*$"))o=o with{State="VERSION_INCOMPATIBLE",Explanation="The CLI server version line must match 0.40.2 exactly."};
        if(workspacePython is not null&&o.State=="READY"&&Regex.Matches(ollama.Text,@"(?im)(?:ollama version is|client version is)\s+(\d+\.\d+\.\d+)").Any(m=>m.Groups[1].Value!="0.40.2"))o=o with{State="VERSION_INCOMPATIBLE",Explanation="Reported CLI client/server versions disagree."};
        var g=new DependencyReadiness("gemma","Gemma 4 E4B",Model+" · "+Digest,"Not observed","UNKNOWN","Model identity cannot be verified until the local API is available.");
        string apiStage="version";
        try
        {
            string? version=await platform.Metadata("version");
            if(version is null){o=o with{LocalApiObservation="UNAVAILABLE"};if(o.State=="READY")o=o with{State="INSTALLED_NOT_RUNNING",Explanation="Installed, but the local API is not running."};}
            else
            {
                o=o with{LocalApiObservation="RESPONSE_RECEIVED"};
                using var v=JsonDocument.Parse(version);string actual=v.RootElement.GetProperty("version").GetString()!;
                o=o with{Observed=ollama.Text+"; API "+actual,State=!ollama.Installed?"CHECK_FAILED":o.State=="READY"&&actual=="0.40.2"?"READY":"VERSION_INCOMPATIBLE",Explanation="Client and local API must both match the approved version."};
                if(workspacePython is not null&&o.State=="READY")
                {
                    bool? associated=ollama.Executable is not null&&ollama.Sha256 is not null?await platform.ServerMatches(ollama.Executable,ollama.Sha256):false;
                    o=o with{State=associated==true?"READY":"RUNTIME_API_ASSOCIATION_UNVERIFIED",Explanation=(associated==true?"CLI version and owning API listener image agree. Executable version metadata is advisory.":"The responding API could not be bound to the discovered executable bytes. Agent readiness remains blocked.")+" Executable: "+ollama.Executable+"; SHA-256: "+ollama.Sha256};
                }
                apiStage="tags";
                string? tags=await platform.Metadata("tags");
                if(tags is not null)
                {
                    using var t=JsonDocument.Parse(tags);
                    var models=t.RootElement.GetProperty("models").EnumerateArray().Where(m=>m.GetProperty("name").GetString()==Model).ToArray();
                    g=models.Length==0?g with{State="MODEL_NOT_AVAILABLE",Observed="Model not listed",Explanation="The approved model is not installed. No download was attempted."}:models.Length==1&&(models[0].GetProperty("digest").GetString()==Digest||models[0].GetProperty("digest").GetString()=="sha256:"+Digest)?g with{State="READY",Observed=Model+" · "+Digest,Explanation="Name and digest verified through metadata only."}:g with{State="MODEL_IDENTITY_MISMATCH",Observed="Listed model does not match the approved digest",Explanation="Do not replace or upgrade automatically."};
                }
            }
        }
        catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {o=o with{State="CHECK_FAILED",LocalApiObservation=o.LocalApiObservation=="RESPONSE_RECEIVED"||e is JsonException or KeyNotFoundException or InvalidOperationException||e is HttpRequestException {StatusCode:not null}?"UNEXPECTED_RESPONSE":"UNAVAILABLE",Explanation="Could not verify the local API response. Recheck after reviewing Ollama. Endpoint: "+apiStage+"; failure: "+e.GetType().Name+"."};g=g with{State="UNKNOWN"};}
        return new(DateTimeOffset.UtcNow,workspace is null?new[]{p,r,o,g}:new[]{p,Row("workspace-python","Python — Workspace Runtime","3.14.0 · workspace interpreter",workspace,"3.14.0"),r,o,g});
    }
    public async Task<string> StartOllama(bool userInitiated)
    {
        if(!userInitiated)return "Explicit user action is required.";
        if(starting)return "Startup is already in progress.";
        starting=true;
        try
        {
            if(await platform.Metadata("version") is not null)return "Ollama is already running. Check the environment again.";
            if(platform.IsServerProcessPresent())return "An Ollama process is already present. Check its status before trying again.";
            var v=installedOllama;
            if(v is null||!v.Installed||v.ExitCode!=0||v.Executable is null||v.Sha256 is null||!Regex.IsMatch(v.Text,@"(?<![0-9.])0\.40\.2(?![0-9.])"))return "Check the installed, compatible Ollama executable first.";
            if(!platform.StartServer(v.Executable,v.Sha256))return "Could not start the verified Ollama executable. Check the installation.";
            for(int i=0;i<8;i++){await platform.Delay();if(await platform.Metadata("version") is not null)return "Ollama API is available. Check the environment again to verify identities.";}
            return "Ollama did not become available within the bounded startup check. Check its status; no retry was started.";
        }
        catch(Exception e) when(e is IOException or HttpRequestException or TaskCanceledException or System.ComponentModel.Win32Exception or UnauthorizedAccessException){return "Could not confirm Ollama startup. Review its status and recheck; no automatic retry was performed.";}
        finally{starting=false;}
    }
}
public sealed class WindowsReadinessPlatform:IReadinessPlatform
{
    static string? Locate(string name)
    {
        if(App.IntegrationPaths is ApplicationPaths paths)
        {
            if(name=="ollama.exe")return OllamaDiscovery.Resolve(paths.Base);
            name=name switch {"relate.exe"=>paths.Relate,_=>name};
            if(!Path.IsPathFullyQualified(name))return null;
            SafePath.NoLinks(name);
        }
        if(Path.IsPathFullyQualified(name))return File.Exists(name)?name:null;
        // Search only executable PATH entries, never the current working directory.
        foreach(string folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator))
        {
            if(!Path.IsPathFullyQualified(folder))continue;
            foreach(string candidate in new[]{name,Path.HasExtension(name)?name:name+".exe"})
            {string p=Path.Combine(folder,candidate);if(File.Exists(p))return Path.GetFullPath(p);}
        }
        return null;
    }
    static string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    public async Task<VersionObservation> Version(string executable,string[] arguments)
    {
        var discovery=executable=="ollama.exe"?OllamaDiscovery.InspectInstallation(App.IntegrationPaths?.Base??AppContext.BaseDirectory):null;
        VersionObservation WithDiscovery(VersionObservation v)=>discovery is null?v:v with{InstallationDiscovery=discovery.State,DiscoveryDetail=discovery.Detail};
        string? path;
        try{path=Locate(executable);}catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException){return WithDiscovery(new(false,-1,"Executable discovery failed",null,null));}
        if(path is null)return WithDiscovery(new(false,-1,"Not installed",null,null));
        try
        {
            string hash=Hash(path);var info=new ProcessStartInfo(path){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};foreach(string arg in arguments)info.ArgumentList.Add(arg);
            using var child=Process.Start(info)!;using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5));
            async Task<string> Read(StreamReader reader){var chars=new char[8193];int total=0,count;while((count=await reader.ReadAsync(chars.AsMemory(total,chars.Length-total),timeout.Token))>0){total+=count;if(total>8192)throw new IOException("Version output exceeds limit.");}return new string(chars,0,total);}
            try{var stdout=Read(child.StandardOutput);var stderr=Read(child.StandardError);await child.WaitForExitAsync(timeout.Token);string text=((await stdout)+"\n"+(await stderr)).Trim();if(Hash(path)!=hash)throw new IOException("Executable changed during verification.");return WithDiscovery(new(true,child.ExitCode,text,path,hash));}
            finally{if(!child.HasExited){child.Kill(true);await child.WaitForExitAsync();}}
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or OperationCanceledException){return WithDiscovery(new(true,-1,"Version check failed",path,null));}
    }
    public async Task<string?> Metadata(string endpoint)
    {
        if(endpoint is not ("version" or "tags"))throw new InvalidOperationException("Metadata endpoint not allowed.");
        using var handler=new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false};using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(2)};
        try{using var response=await client.GetAsync("http://127.0.0.1:11434/api/"+endpoint,HttpCompletionOption.ResponseHeadersRead);response.EnsureSuccessStatusCode();using var stream=await response.Content.ReadAsStreamAsync();using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(2));using var data=new MemoryStream();var buffer=new byte[4096];int n;while((n=await stream.ReadAsync(buffer,timeout.Token))>0){if(data.Length+n>262144)throw new HttpRequestException("Metadata exceeds limit.");data.Write(buffer,0,n);}return System.Text.Encoding.UTF8.GetString(data.ToArray());}
        catch(HttpRequestException e) when(e.InnerException is SocketException socket&&socket.SocketErrorCode==SocketError.ConnectionRefused){return null;}
    }
    public bool IsServerProcessPresent()
    {foreach(string name in new[]{"ollama","ollama app"}){var processes=Process.GetProcessesByName(name);bool any=processes.Length>0;foreach(var process in processes)process.Dispose();if(any)return true;}return false;}
    public bool StartServer(string executable,string sha256)
    {
        if(!Path.IsPathFullyQualified(executable)||!File.Exists(executable)||(File.GetAttributes(executable)&FileAttributes.ReparsePoint)!=0||Hash(executable)!=sha256||IsServerProcessPresent())return false;
        // Supported standalone server, no shell/elevation, no network/startup setting changes.
        var info=new ProcessStartInfo(executable){UseShellExecute=false,CreateNoWindow=true};info.ArgumentList.Add("serve");
        // User's non-default server binding is not overridden or started as a different listener.
        if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OLLAMA_HOST")))return false;
        using var started=Process.Start(info);return started is not null;
    }
    public Task Delay()=>Task.Delay(500);
    public Task<bool?> ServerMatches(string executable,string sha256)=>Task.FromResult<bool?>(OllamaDiscovery.ListenerMatches(executable,sha256));
}
