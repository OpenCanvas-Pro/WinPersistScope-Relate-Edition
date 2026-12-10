using System.Diagnostics;
using System.IO;
using System.Text.Json;
namespace RelatePreview;
public partial class MainWindow
{
    bool modelPreflightReady;
    bool modelPreflightChecking;
    string? modelPreflightGeneration;
    JsonElement? modelPreflightDiagnostic;
    internal Func<Task<JsonElement>>? ControlledModelPreflight {get;set;}
    async Task VerifyProductModel()
    {
        modelPreflightReady=false;modelPreflightGeneration=null;
        if(integrationPaths?.ProductGoverned!=true)return;
        if(datasetCoordinator?.Current is not DatasetSession session){Status.Text="Activate a dataset before verifying the integrated model runtime.";return;}
        modelPreflightChecking=true;var elapsed=Stopwatch.StartNew();
        modelPreflightDiagnostic=JsonSerializer.SerializeToElement(new{state="MODEL_PREFLIGHT_CHECKING"});Availability();
        try
        {
            JsonElement result;
            if(ControlledModelPreflight is not null)result=await ControlledModelPreflight();
            else
            {
                var runtime=readiness.ObservedOllama;
                if(runtime?.Executable is null||runtime.Sha256 is null||BundledDatasetRegistry.Hash(runtime.Executable)!=runtime.Sha256||!OllamaDiscovery.ListenerMatches(runtime.Executable,runtime.Sha256))throw new IOException("Ollama runtime/API identity changed before model preflight.");
                var start=new ProcessStartInfo(integrationPaths.SmithPython){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=integrationPaths.Resources};
                start.ArgumentList.Add("-B");start.ArgumentList.Add(Path.Combine(integrationPaths.Resources,"relate-preview","bridge","product_model_preflight.py"));integrationPaths.Configure(start,session.Generation);
                using var child=Process.Start(start)??throw new IOException("Preflight unavailable");using var timeout=CancellationTokenSource.CreateLinkedTokenSource(datasetCancellation?.Token??CancellationToken.None);timeout.CancelAfter(TimeSpan.FromSeconds(180));
                async Task<string> Read(StreamReader reader){var buffer=new char[65537];int used=0,n;while((n=await reader.ReadAsync(buffer.AsMemory(used,buffer.Length-used),timeout.Token))>0){used+=n;if(used>65536)throw new IOException("Preflight output bound");}return new string(buffer,0,used);}
                try{var stdout=Read(child.StandardOutput);var stderr=Read(child.StandardError);await child.WaitForExitAsync(timeout.Token);string raw=await stdout;await stderr;using var json=JsonDocument.Parse(raw);result=json.RootElement.Clone();if(child.ExitCode!=0){modelPreflightDiagnostic=result;return;}}
                finally{if(!child.HasExited){child.Kill(true);await child.WaitForExitAsync();}}
            }
            modelPreflightDiagnostic=result;
            modelPreflightReady=datasetCoordinator.Current?.Generation==session.Generation&&result.GetProperty("state").GetString()=="MODEL_PREFLIGHT_READY"&&result.GetProperty("model").GetString()==EnvironmentReadiness.Model&&result.GetProperty("digest").GetString()==EnvironmentReadiness.Digest;
            if(modelPreflightReady)modelPreflightGeneration=session.Generation;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or OperationCanceledException or System.ComponentModel.Win32Exception or JsonException or KeyNotFoundException or InvalidOperationException)
        {modelPreflightDiagnostic=JsonSerializer.SerializeToElement(new{state="MODEL_PREFLIGHT_BLOCKED",reason=e.Message,errorType=e.GetType().Name});}
        finally
        {
            modelPreflightChecking=false;
            try
            {
                string path=SafePath.Child(session.Work,"model-preflight-observations.jsonl");
                byte[] raw=System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{schema="wps.model-preflight-observation/1",observedAt=DateTimeOffset.UtcNow,elapsedMs=elapsed.Elapsed.TotalMilliseconds,sessionGeneration=session.Generation,datasetId=session.DatasetId,currentGenerationMatches=datasetCoordinator.Current?.Generation==session.Generation,ready=modelPreflightReady,diagnostic=modelPreflightDiagnostic,noInference=true,noRelateQuery=true})+"\n");
                using var output=new FileStream(path,FileMode.Append,FileAccess.Write,FileShare.Read);output.Write(raw);output.Flush(true);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){modelPreflightReady=false;modelPreflightGeneration=null;modelPreflightDiagnostic=JsonSerializer.SerializeToElement(new{state="MODEL_PREFLIGHT_BLOCKED",reason="PREFLIGHT_OBSERVATION_WRITE_FAILED",errorType=e.GetType().Name});}
        }
    }
    void UpdateProductModelReadiness()
    {
        if(environmentObservation is null)return;
        environmentObservation=environmentObservation with{Dependencies=environmentObservation.Dependencies.Select(d=>d.Id=="gemma"&&d.State is "READY" or "MODEL_PREFLIGHT_BLOCKED"?d with{State=modelPreflightReady?"READY":"MODEL_PREFLIGHT_BLOCKED",Explanation=modelPreflightReady?"Approved model identity and full frozen preflight verified for the active dataset generation.":"Model name/digest metadata matched, but the full frozen preflight is not verified. See the latest model verification diagnostic; SMITH remains unavailable."}:d).ToArray()};
    }
}
