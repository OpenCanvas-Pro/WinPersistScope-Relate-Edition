using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
namespace RelatePreview;

public interface ILocalAiTransport
{
    Task<string?> Metadata(string endpoint,CancellationToken cancellation);
    Task<string> Preload(JsonElement request,CancellationToken cancellation);
}
// Separate runtime operation: never receives questions, snapshots, authorization or evidence.
public sealed class LocalAiPreparation
{
    public const int Context=8192;
    public const string Retention="10m";
    readonly ILocalAiTransport transport;
    CancellationTokenSource? cancellation;
    public bool Automatic {get;set;}=true; // Session preference; explicit opt-out retained for this session.
    public bool IsBusy {get;private set;}
    public bool CompletionUncertain {get;private set;}
    public string State {get;private set;}="Model residency not verified";
    public string Explanation {get;private set;}="Prepare the model to reduce first-request loading latency.";
    public DateTimeOffset? ObservedAt {get;private set;}
    public DateTimeOffset? ExpiresAt {get;private set;}
    public int MetadataRequests {get;private set;}
    public int PreloadRequests {get;private set;}
    public JsonElement? Diagnostics {get;private set;}
    public event Action? Changed;
    public LocalAiPreparation(ILocalAiTransport transport)=>this.transport=transport;
    void Status(string state,string explanation){State=state;Explanation=explanation;Changed?.Invoke();}
    public void Invalidate(){ObservedAt=null;ExpiresAt=null;if(!IsBusy)Status("Model residency not verified","Refresh the environment check to observe residency again.");}
    public void Cancel()=>cancellation?.Cancel();
    public static JsonElement Request()=>JsonSerializer.SerializeToElement(new{model=EnvironmentReadiness.Model,messages=Array.Empty<object>(),stream=false,think=false,keep_alive=Retention,options=new{temperature=0,num_ctx=Context,num_predict=1000}});
    static bool Identity(JsonElement m)=> (m.TryGetProperty("name",out var n)&&n.GetString()==EnvironmentReadiness.Model||m.TryGetProperty("model",out n)&&n.GetString()==EnvironmentReadiness.Model)&&(m.GetProperty("digest").GetString()==EnvironmentReadiness.Digest||m.GetProperty("digest").GetString()=="sha256:"+EnvironmentReadiness.Digest);
    async Task<string> Observe(CancellationToken ct)
    {
        MetadataRequests++;string? raw=await transport.Metadata("ps",ct);ObservedAt=DateTimeOffset.UtcNow;ExpiresAt=null;
        if(raw is null){Status("Model residency not verified","Local running-model metadata is unavailable.");return "UNKNOWN";}
        using var doc=JsonDocument.Parse(raw);var models=doc.RootElement.GetProperty("models").EnumerateArray().ToArray();
        var matches=models.Where(m=>m.TryGetProperty("name",out var n)&&n.GetString()==EnvironmentReadiness.Model||m.TryGetProperty("model",out n)&&n.GetString()==EnvironmentReadiness.Model).ToArray();
        if(matches.Length==0&&models.Length>0){Status("Model preparation unavailable","Other local models are resident. No load or eviction was requested.");return "OTHER_MODELS_RESIDENT";}
        if(matches.Length==0){Status("Model not loaded","Approved model not listed in running-model metadata at this check.");return "ABSENT";}
        if(matches.Length!=1||!Identity(matches[0])){Status("Model preparation unavailable","Running-model identity mismatch.");return "MISMATCH";}
        var match=matches[0];if(!match.TryGetProperty("expires_at",out var expiry)||!expiry.TryGetDateTimeOffset(out var expires)||expires<=DateTimeOffset.UtcNow){Status("Model residency not verified","Running-model expiry is missing or expired.");return "UNKNOWN";}
        ExpiresAt=expires;
        if(!match.TryGetProperty("context_length",out var context)||context.ValueKind!=JsonValueKind.Number||!context.TryGetInt32(out int size)){Status("Model loaded","Identity verified; runtime context compatibility not observed.");return "CONTEXT_UNKNOWN";}
        if(size!=Context){Status("Model preparation unavailable","Model is resident with a different context. No reload or eviction was requested.");return "CONTEXT_MISMATCH";}
        Status("Model loaded","Identity and 8192-token context observed. Other runner settings are not exposed; residency may expire or change.");return "COMPATIBLE";
    }
    public async Task Refresh()
    {
        if(IsBusy)return;
        IsBusy=true;Changed?.Invoke();
        try{using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(4));await Observe(timeout.Token);}
        catch(Exception e) when(e is InvalidDataException or HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException){ObservedAt=null;ExpiresAt=null;Status("Model residency not verified","Running-model metadata could not be verified.");}
        finally{IsBusy=false;Changed?.Invoke();}
    }
    public async Task Prepare(Func<Task<ReadinessObservation>> verify,Func<bool> canPrepare,Func<IDisposable>? acquireLease=null)
    {
        if(IsBusy||CompletionUncertain||!canPrepare())return;
        IsBusy=true;cancellation=new CancellationTokenSource(TimeSpan.FromSeconds(120));int metadataBefore=MetadataRequests,preloadBefore=PreloadRequests;bool dispatched=false;IDisposable? lease=null;var clock=Stopwatch.StartNew();double? loadMs=null;string outcome="UNAVAILABLE";
        Status("Loading model...","Verifying approved runtime identities before preparation.");
        try
        {
            lease=acquireLease?.Invoke();
            var verified=await verify();cancellation.Token.ThrowIfCancellationRequested();
            var roles=verified.Dependencies.Select(d=>d.Id).Order().ToArray();
            if(!verified.Ready||!(roles.SequenceEqual(new[]{"gemma","ollama","python","relate"})||roles.SequenceEqual(new[]{"gemma","ollama","python","relate","workspace-python"}))||!canPrepare()){Status("Model preparation unavailable","Required runtime identities or lifecycle conditions are not verified.");return;}
            string resident=await Observe(cancellation.Token);
            if(resident!="ABSENT"){outcome="NO_PRELOAD_"+resident;return;}
            cancellation.Token.ThrowIfCancellationRequested();if(!canPrepare())return;
            Status("Loading model...","Preparing local AI using system RAM/VRAM. No investigation is authorized.");
            dispatched=true;PreloadRequests++;string raw=await transport.Preload(Request(),cancellation.Token);cancellation.Token.ThrowIfCancellationRequested();
            using var response=JsonDocument.Parse(raw);var r=response.RootElement;
            if(r.GetProperty("done").ValueKind!=JsonValueKind.True||r.GetProperty("done_reason").GetString()!="load"||r.GetProperty("model").GetString()!=EnvironmentReadiness.Model)throw new InvalidDataException("Unexpected preload completion.");
            if(r.TryGetProperty("message",out var msg)&&(msg.TryGetProperty("content",out var content)&&!string.IsNullOrEmpty(content.GetString())||msg.TryGetProperty("thinking",out var thought)&&!string.IsNullOrEmpty(thought.GetString())||msg.TryGetProperty("tool_calls",out var tools)&&tools.GetArrayLength()>0))throw new InvalidDataException("Unexpected generated content.");
            if(r.TryGetProperty("eval_count",out var count)&&count.GetInt64()!=0)throw new InvalidDataException("Unexpected generation count.");
            if(r.TryGetProperty("load_duration",out var load)&&load.TryGetInt64(out long ns)&&ns>=0)loadMs=ns/1_000_000d;
            // Request completion confirmed; absence/unavailability here is not a successful residency claim.
            dispatched=false;
            string observed=await Observe(cancellation.Token);outcome="COMPLETED_"+observed;
            if(observed!="COMPATIBLE"&&observed!="CONTEXT_UNKNOWN")Status("Model residency not verified","Preparation completed, but compatible residency could not be confirmed.");
        }
        catch(Exception e) when(e is InvalidDataException or HttpRequestException or OperationCanceledException or IOException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            CompletionUncertain=dispatched;ObservedAt=null;ExpiresAt=null;outcome=dispatched?"COMPLETION_UNCERTAIN":"FAILED_BEFORE_DISPATCH";
            Status("Model preparation failed",dispatched?"External completion is uncertain. Model-assisted requests are blocked for this session; no unload or retry was requested.":"Preparation cancelled or unavailable before model dispatch. No investigation was started.");
        }
        finally
        {
            Diagnostics=JsonSerializer.SerializeToElement(new{operation="LOCAL_MODEL_PREPARATION",status=outcome,residencyMetadataRequests=MetadataRequests-metadataBefore,preparationApiRequests=PreloadRequests-preloadBefore,textGenerationRequests=0,plannerCalls=0,narratorCalls=0,graphRetrievalAttempts=0,totalPreparationMs=clock.Elapsed.TotalMilliseconds,reportedLoadMs=loadMs,reportedLoadStatus=loadMs.HasValue?"OBSERVED":"NOT_OBSERVED",requestedContext=Context,requestedRetention=Retention,residencyState=State,observedAt=ObservedAt,expiresAt=ExpiresAt,completionUncertain=CompletionUncertain,investigationAuthorization=false});
            lease?.Dispose();cancellation.Dispose();cancellation=null;IsBusy=false;Changed?.Invoke();
        }
    }
}
public sealed class LocalOllamaTransport:ILocalAiTransport
{
    public const string Base="http://127.0.0.1:11434/api/";
    async Task<string?> Send(string endpoint,JsonElement? body,CancellationToken ct)
    {
        using var handler=new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false};using var client=new HttpClient(handler){Timeout=Timeout.InfiniteTimeSpan};
        using var request=new HttpRequestMessage(body.HasValue?HttpMethod.Post:HttpMethod.Get,Base+endpoint);
        if(body.HasValue)request.Content=new StringContent(body.Value.GetRawText(),Encoding.UTF8,"application/json");
        using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();
        using var stream=await response.Content.ReadAsStreamAsync(ct);using var data=new MemoryStream();var buffer=new byte[4096];int n;
        while((n=await stream.ReadAsync(buffer,ct))>0){if(data.Length+n>262144)throw new InvalidDataException("Runtime response exceeds limit.");data.Write(buffer,0,n);}return Encoding.UTF8.GetString(data.ToArray());
    }
    public Task<string?> Metadata(string endpoint,CancellationToken ct)=>endpoint=="ps"?Send(endpoint,null,ct):throw new InvalidOperationException("Residency endpoint not allowed.");
    public async Task<string> Preload(JsonElement request,CancellationToken ct)
    {
        if(request.GetRawText()!=LocalAiPreparation.Request().GetRawText())throw new InvalidOperationException("Preparation request outside contract.");
        return await Send("chat",request,ct)??throw new InvalidDataException("Empty preparation response.");
    }
}

// Reuse the existing Python host session.lock byte-range lease, not a new lock protocol.
internal static class PreparationSessionLease
{
    internal static IDisposable Acquire(string root,string profile,string? stateRoot=null)
    {
        string local=Path.GetFullPath(stateRoot??Path.Combine(root,".local"));
        using var doc=JsonDocument.Parse(File.ReadAllBytes(profile));string work=Path.GetFullPath(doc.RootElement.GetProperty("workRoot").GetString()!);
        if(!work.StartsWith(local+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!Directory.Exists(work))throw new IOException("Managed session unavailable.");
        for(var dir=new DirectoryInfo(work);dir is not null;dir=dir.Parent){if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Reparse point refused.");if(dir.FullName.Equals(local,StringComparison.OrdinalIgnoreCase))break;}
        string path=Path.Combine(work,"session.lock");if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Reparse lock refused.");
        var lease=new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.ReadWrite);
        try{if(lease.Length==0){lease.WriteByte((byte)'0');lease.Flush();}lease.Lock(0,1);return lease;}catch{lease.Dispose();throw;}
    }
}
