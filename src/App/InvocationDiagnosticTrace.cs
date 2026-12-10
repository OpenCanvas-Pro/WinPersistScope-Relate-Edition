using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace RelatePreview;

// Opt-in advisory observation only. No policy, transport, consent or decision authority.
internal sealed class InvocationDiagnosticTrace
{
    readonly string directory,id,question,questionHash,authorization,mode;
    readonly Stopwatch elapsed=Stopwatch.StartNew();
    readonly DateTimeOffset started=DateTimeOffset.UtcNow;
    readonly List<string> errors=new();
    StreamWriter? writer;
    int attempted,recorded,calls,hostAttempts,hostStarts,assessments,renders;
    string previousHash="",response="";
    JsonElement? decision,routing;
    bool finished;
    string? assemblySha256;
    internal static InvocationDiagnosticTrace? Begin(string? directory,string id,string question,string authorization,string mode)
        =>directory is null?null:new(directory,id,question,authorization,mode);
    InvocationDiagnosticTrace(string directory,string id,string question,string authorization,string mode)
    {
        this.directory=directory;this.id=id;this.question=question;this.authorization=authorization;this.mode=mode;
        questionHash=Hash(Encoding.UTF8.GetBytes(question));
        try
        {
            assemblySha256=Hash(File.ReadAllBytes(typeof(InvocationDiagnosticTrace).Assembly.Location));
            Directory.CreateDirectory(directory);
            writer=new StreamWriter(new FileStream(Path.Combine(directory,id+".events.jsonl"),FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
        }
        catch(Exception e){errors.Add("open:"+e.GetType().Name);}
        Emit("request.begin",new{authorizationMode=authorization,captureMode=mode,questionSha256=questionHash,assemblySha256,processId=Environment.ProcessId});
    }
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    void Emit(string name,object? data)
    {
        if(finished)return;
        attempted++;
        try
        {
            if(writer is null)throw new IOException("Trace writer unavailable");
            string line=JsonSerializer.Serialize(new{sequence=attempted,utc=DateTimeOffset.UtcNow,elapsedMs=elapsed.Elapsed.TotalMilliseconds,requestId=id,questionSha256=questionHash,name,data,previousHash});
            writer.WriteLine(line);writer.Flush();previousHash=Hash(Encoding.UTF8.GetBytes(line));recorded++;
        }
        catch(Exception e){errors.Add(name+":"+e.GetType().Name);}
    }
    internal void Assessment(JsonElement meaning,JsonElement? route)
    {
        assessments++;decision=meaning.Clone();routing=route?.Clone();
        Emit("assessment.complete",new{decision,routing});
    }
    internal void Rendered(string text){renders++;response=text;Emit("terminal.rendered",new{text,responseSha256=Hash(Encoding.UTF8.GetBytes(text))});}
    internal void CallEntry(object request)
    {
        calls++;
        // Only operation and correlation: never serialize consent tokens or request bodies.
        try
        {
            string? operation=request.GetType().GetProperty("operation")?.GetValue(request)?.ToString();
            string? requestId=request.GetType().GetProperty("planId")?.GetValue(request)?.ToString();
            Emit("Call.entry",new{operation,requestPlanId=requestId});
        }
        catch(Exception e){errors.Add("Call.entry:"+e.GetType().Name);}
    }
    internal void HostStartAttempt(){hostAttempts++;Emit("host.start.attempt",new{meaning="Process.Start boundary; not host entry or inference"});}
    internal void HostStartSuccess(int processId){hostStarts++;Emit("host.start.success",new{processId,meaning="Process started; host/worker code entry not independently observed"});}
    static string? Value(JsonElement? value,string key)=>value.HasValue&&value.Value.ValueKind==JsonValueKind.Object&&value.Value.TryGetProperty(key,out var property)&&property.ValueKind==JsonValueKind.String?property.GetString():null;
    internal void Complete()
    {
        try{Finish();}catch(Exception){finished=true;try{writer?.Dispose();}catch(Exception){}}
    }
    void Finish()
    {
        if(finished)return;
        Emit("request.end",new{callEntries=calls,hostStartAttempts=hostAttempts,hostStartSuccesses=hostStarts,assessments,renderedResponses=renders});
        try{writer?.Flush();if(writer?.BaseStream is FileStream stream)stream.Flush(true);writer?.Dispose();}
        catch(Exception e){errors.Add("close:"+e.GetType().Name);}
        finished=true;
        bool complete=errors.Count==0&&attempted==recorded;
        bool expected=questionHash=="d7504bb2e33bea702f63e072fd2178c3309898c9c109c0e1c95295a87435354c"&&Value(decision,"disposition")=="CLARIFY"&&Value(decision,"reason")=="ORIGINAL_INTENT_UNRESOLVED"&&Value(routing,"recognitionRoute")=="HISTORICAL_FALLBACK";
        bool noDispatch=complete&&calls==0&&hostAttempts==0&&hostStarts==0&&assessments==1&&renders==1&&expected;
        // This is eligibility for external reconciliation, never a claim of LIVE based on doubles.
        bool eligible=noDispatch&&authorization=="MANUAL"&&mode=="LIVE_WPF";
        var receipt=new{protocol="wps.smith.invocation-diagnostic/0.1",status=complete?"CAPTURE_COMPLETE":"CAPTURE_INCOMPLETE",captureMode=mode,assemblySha256,processId=Environment.ProcessId,requestId=id,question,questionSha256=questionHash,utcStart=started,utcEnd=DateTimeOffset.UtcNow,elapsedMs=elapsed.Elapsed.TotalMilliseconds,authorizationMode=authorization,decision,routing,responseText=response,responseOrigin=calls==0?"DETERMINISTIC_WPF":"HOST_PATH_REQUIRES_RECONCILIATION",eventsAttempted=attempted,eventsRecorded=recorded,eventsLostOrFailed=attempted-recorded,errorCount=errors.Count,errors,lastEventHash=previousHash,flushConfirmed=complete,counts=new{callEntries=calls,hostStartAttempts=hostAttempts,hostStartSuccesses=hostStarts},negativeProofEligible=eligible,actualInferenceRequests=eligible?(int?)0:null,llmParticipationClassification=eligible?"PENDING_INDEPENDENT_TRACE_AND_IDENTITY_RECONCILIATION":"INCONCLUSIVE_OBSERVABILITY",downstream=new{hostEntry=noDispatch?"NOT_REACHED_BY_REQUEST":"UNKNOWN",workerEntry=noDispatch?"NOT_REACHED_BY_REQUEST":"UNKNOWN",gateG1=noDispatch?"NOT_REACHED_BY_REQUEST":"UNKNOWN",ollamaInference=noDispatch?"NOT_REACHED_BY_REQUEST":"UNKNOWN",retrieval=noDispatch?"NOT_REACHED_BY_REQUEST":"UNKNOWN"},limitations=new[]{"WPF-only trace; a host start is not worker/G1/HTTP observation.","Negative conclusion requires external code/build identity and trace-chain verification; no global Ollama inactivity claim.","This advisory trace changes no policy, consent, or operational guard."}};
        try
        {
            string path=Path.Combine(directory,id+".receipt.json");byte[] bytes=JsonSerializer.SerializeToUtf8Bytes(receipt,new JsonSerializerOptions{WriteIndented=true});
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read)){file.Write(bytes);file.Flush(true);}
            using var hashFile=new FileStream(path+".sha256",FileMode.CreateNew,FileAccess.Write,FileShare.Read);hashFile.Write(Encoding.ASCII.GetBytes(Hash(bytes)));hashFile.Flush(true);
        }
        catch(Exception){/* Missing/mismatching receipt or sidecar is never qualified negative evidence. */}
    }
}
