using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace RelatePreview;

internal sealed record DatasetSession(string DatasetId, string Generation, string Profile, string Work, JsonElement Active);
internal sealed class DatasetActivationCoordinator : IDisposable
{
    readonly ApplicationPaths paths;
    readonly BundledDatasetRegistry registry;
    readonly FileStream instance;
    readonly SemaphoreSlim gate = new(1,1);
    internal DatasetSession? Current {get; private set;}
    internal bool IsBusy {get; private set;}
    internal bool RecoveryRequired {get; private set;}
    internal Action<string>? TransitionObserved {get;set;} // Offline fault injection, never a bypass.
    string StateFile(string file) => SafePath.Child(paths.State,file);
    internal DatasetActivationCoordinator(ApplicationPaths paths, BundledDatasetRegistry registry)
    {
        this.paths=paths;this.registry=registry;
        instance=new FileStream(StateFile("application.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        RecoveryRequired=File.Exists(StateFile("activation-journal.json"));
        // Old state is never resumed as authority, including after a clean restart.
        if(File.Exists(StateFile("active-session.json")))
        {
            var old=SafePath.ReadJson(StateFile("active-session.json"));
            string work=SafePath.Child(paths.State,old.GetProperty("workRelative").GetString()!);
            using var lease=AcquireStopped(work); Retire(work);
        }
    }
    void Step(string state) => TransitionObserved?.Invoke(state);
    internal string? Preferred()
    {
        if(!File.Exists(StateFile("dataset-preference.json")))return null;
        var p=SafePath.ReadJson(StateFile("dataset-preference.json"));
        if(p.GetProperty("schema").GetString()!="wps.dataset-preference/1")throw new IOException("Preference schema invalid.");
        string id=p.GetProperty("datasetId").GetString()!;
        if(!registry.Datasets.Any(d=>d.Id==id))throw new IOException("Preference outside fixed allowlist.");return id;
    }
    static FileStream AcquireStopped(string work)
    {
        SafePath.NoLinks(work);
        if(File.Exists(Path.Combine(work,"blocked.json")) || (Directory.Exists(work) && Directory.EnumerateFiles(work,"*model-active",SearchOption.AllDirectories).Any())) throw new IOException("Previous process completion is uncertain; explicit review required.");
        string path=SafePath.Child(work,"session.lock");
        if(!Directory.Exists(work))throw new IOException("Previous workspace missing; recovery requires explicit review.");
        var lease=new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.ReadWrite);
        try{if(lease.Length==0){lease.WriteByte(48);lease.Flush();}lease.Lock(0,1);return lease;}catch{lease.Dispose();throw;}
    }
    static void Retire(string work)
    {
        string file=SafePath.Child(work,"context.json");
        if(File.Exists(file)) {var old=JsonNode.Parse(File.ReadAllBytes(file))!.AsObject();old["retired"]=true;SafePath.AtomicJson(file,old);}
    }
    static async Task CopyTree(string source,string target,CancellationToken ct)
    {
        SafePath.NoLinks(source);Directory.CreateDirectory(target);SafePath.NoLinks(target);
        foreach(string file in Directory.GetFiles(source))
        {
            ct.ThrowIfCancellationRequested();SafePath.NoLinks(file);
            string dest=SafePath.Child(target,Path.GetFileName(file));
            using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None))await input.CopyToAsync(output,ct);
            if(BundledDatasetRegistry.Hash(file)!=BundledDatasetRegistry.Hash(dest))throw new IOException("Staging copy changed.");
        }
        foreach(string directory in Directory.GetDirectories(source))await CopyTree(directory,SafePath.Child(target,Path.GetFileName(directory)),ct);
    }
    internal async Task<DatasetSession> Activate(string id, Func<bool> canSwitch, Func<Task> retireUi, CancellationToken ct)
    {
        if(!await gate.WaitAsync(0,ct))throw new IOException("Dataset transition already running.");
        IsBusy=true;
        try
        {
            if(!canSwitch())throw new IOException("An incompatible operation is active.");
            Step("VERIFYING");var verified=registry.Verify(id);ct.ThrowIfCancellationRequested();
            if(Current?.DatasetId==id){registry.VerifyActive(Current.Active,verified.Dataset,Current.Active.GetProperty("engine").GetString()!);return Current;}
            using var previousLease=Current is not null?AcquireStopped(Current.Work):null;
            string generation=Guid.NewGuid().ToString("N"),relative="workspaces/"+id+"/"+generation;
            string work=StateFile(relative);Directory.CreateDirectory(work);
            string engine=SafePath.Child(work,"engine");
            Step("STAGING");await CopyTree(verified.Engine,engine,ct);
            var active=JsonNode.Parse(verified.Active.GetRawText())!.AsObject();active["engine"]=engine;
            var value=JsonSerializer.SerializeToElement(active);registry.VerifyActive(value,verified.Dataset,engine);registry.Verify(id);
            string profile=SafePath.Child(work,"profile.json");
            SafePath.AtomicJson(profile,new{sourceRoot=SafePath.Child(paths.Resources,"contracts"),workRoot=work,model="gemma3:4b",modelDigest="c30276f7dffec93a536d283e15088990454b8d21cf180a3d6eea4959e4147291"});
            SafePath.AtomicJson(SafePath.Child(work,"active.json"),active);
            SafePath.AtomicJson(SafePath.Child(work,"context.json"),new{schema="wps.dataset-context/1",generation,datasetId=id,snapshot=value.GetProperty("snapshot"),retired=false});
            ct.ThrowIfCancellationRequested();if(!canSwitch())throw new IOException("Operation started during staging.");
            Step("INVALIDATING");await retireUi();
            RecoveryRequired=true;
            SafePath.AtomicJson(StateFile("activation-journal.json"),new{schema="wps.dataset-activation/1",generation,datasetId=id,workRelative=relative});
            if(Current is not null){Retire(Current.Work);Current=null;}
            // Cancellation after retirement never resurrects old authority.
            ct.ThrowIfCancellationRequested();Step("COMMITTING");
            SafePath.AtomicJson(StateFile("active-session.json"),new{schema="wps.dataset-session/1",generation,datasetId=id,workRelative=relative});
            Current=new(id,generation,profile,work,value);
            SafePath.AtomicJson(StateFile("dataset-preference.json"),new{schema="wps.dataset-preference/1",datasetId=id});
            File.Delete(StateFile("activation-journal.json"));RecoveryRequired=false;return Current;
        }
        catch { if(Current is not null && File.Exists(SafePath.Child(Current.Work,"context.json")) && SafePath.ReadJson(SafePath.Child(Current.Work,"context.json")).GetProperty("retired").GetBoolean())Current=null;throw; }
        finally{IsBusy=false;gate.Release();}
    }
    internal bool Matches(string generation,string snapshot) => Current is not null && Current.Generation==generation && Current.Active.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString()==snapshot;
    public void Dispose(){if(Current is not null){try{using var lease=AcquireStopped(Current.Work);Retire(Current.Work);}catch(IOException){}}instance.Dispose();gate.Dispose();}
}
