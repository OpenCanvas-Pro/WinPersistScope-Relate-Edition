using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    EnvironmentReadiness readiness=new(new WindowsReadinessPlatform());
    ReadinessObservation? environmentObservation=new(DateTimeOffset.MinValue,new[]{
        new DependencyReadiness("python","Python Runtime","3.13.0 · SMITH operational interpreter","Not observed","NOT_CHECKED","Check the selected SMITH interpreter."),
        new DependencyReadiness("relate","Relate Database Engine","1.2.0","Not observed","NOT_CHECKED","Check the approved engine."),
        new DependencyReadiness("ollama","Ollama Runtime","0.40.2 · local API","Not observed","NOT_CHECKED","Check installation and local API separately."),
        new DependencyReadiness("gemma","Gemma 4 E4B",EnvironmentReadiness.Model,"Not observed","NOT_CHECKED","Verify model metadata without inference.")});
    bool checkingEnvironment;
    LocalAiPreparation localAi=new(new LocalOllamaTransport());
    readonly System.Windows.Threading.DispatcherTimer residencyExpiry=new();
    bool preparationWindowClosed;
    bool residencyObservationStale; // Presentation only; never consulted by admission or preparation.
    void InitializeLocalAiPreparation()
    {
        NaturalLanguage.RuntimeSessionChanged+=()=>{residencyObservationStale=false;localAi.Cancel();localAi.Invalidate();};
        localAi.Changed+=()=>{if(localAi.ObservedAt.HasValue)residencyObservationStale=false;if(localAi.CompletionUncertain&&!blocked)BlockSession();if(preparationWindowClosed)return;residencyExpiry.Stop();if(localAi.ObservedAt.HasValue&&!localAi.IsBusy){var until=localAi.ExpiresAt-DateTimeOffset.UtcNow;residencyExpiry.Interval=until.HasValue&&until.Value>TimeSpan.Zero&&until.Value<TimeSpan.FromSeconds(30)?until.Value:TimeSpan.FromSeconds(30);residencyExpiry.Start();}Availability();};
        residencyExpiry.Tick+=(_,_)=>{residencyExpiry.Stop();residencyObservationStale=localAi.ObservedAt.HasValue;localAi.Invalidate();};
        Closing+=(_,_)=>{preparationWindowClosed=true;residencyExpiry.Stop();localAi.Cancel();};
    }
    bool CanPrepareLocalAi()=>!modelPreflightChecking&&!activatingDataset&&!preparationWindowClosed&&!busy&&!importing&&!blocked&&!offlineGraphPreview&&!graphClosed&&!NaturalLanguage.IsWorking&&!NaturalLanguage.HasPendingSubmission;
    async Task PrepareLocalAi()
    {
        if(environmentObservation?.Ready!=true)return;
        if(integrationPaths?.ProductGoverned==true&&!modelPreflightReady)return;
        ModelContentLease? content=null;
        try
        {
            if(integrationPaths?.ProductGoverned==true)
            {
                if(modelPreflightDiagnostic is not JsonElement previous)return;
                content=ModelContentLease.Acquire(previous);
                await VerifyProductModel();UpdateProductModelReadiness();
                if(!modelPreflightReady||modelPreflightDiagnostic is not JsonElement fresh)return;
                content.ValidateBinding(fresh);
            }
            bool Guarded(){content?.ValidateCurrent();return CanPrepareLocalAi();}
            await localAi.Prepare(()=>readiness.Check(python,integrationPaths?.ProductGoverned==true?integrationPaths.WorkspacePython:null),Guarded,()=>PreparationSessionLease.Acquire(root,profile,integrationPaths?.State));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception or KeyNotFoundException or JsonException)
        {modelPreflightReady=false;modelPreflightGeneration=null;modelPreflightDiagnostic=JsonSerializer.SerializeToElement(new{state="MODEL_PREFLIGHT_BLOCKED",reason="MODEL_CONTENT_LEASE_REVERIFY_REQUIRED",errorType=e.GetType().Name});UpdateProductModelReadiness();}
        finally{content?.Dispose();Availability();}
    }
    void AddLocalAiControls(StackPanel body)
    {
        body.Children.Add(new Separator{Margin=new Thickness(0,10,0,8)});

        if(integrationPaths?.ProductGoverned==true)
        {
            body.Children.Add(PolishVisuals.Text(modelPreflightChecking?"Verifying model identity…":localAi.IsBusy?"SMITH preparing · wait for local AI preparation to finish":modelPreflightReady?"SMITH ready":"SMITH unavailable · full model preflight not verified",15,true));
            if(modelPreflightReady&&!modelPreflightChecking&&!localAi.IsBusy)body.Children.Add(PolishVisuals.Text("Approved runtime and model identity verified. Applicable preflight checks passed; investigation admission remains separate.",12,false,"Muted"));
            if(modelPreflightDiagnostic.HasValue){var details=new Expander{Header="Latest model verification diagnostic",Content=new SelectableText{Text=JsonSerializer.Serialize(modelPreflightDiagnostic.Value,new JsonSerializerOptions{WriteIndented=true}),TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,6,0,6)};details.SetResourceReference(Control.ForegroundProperty,"Muted");body.Children.Add(details);}
        }
        var residency=ModelResidencyPresentation.Current(localAi.State,localAi.Explanation,residencyObservationStale,localAi.CompletionUncertain);
        body.Children.Add(new Separator{Margin=new Thickness(0,10,0,8)});
        body.Children.Add(PolishVisuals.Text(residency.Title,15,true));
        body.Children.Add(PolishVisuals.Text(residency.Description,12,false,"Muted"));
        if(localAi.Diagnostics.HasValue)
        {
            body.Children.Add(new Separator{Margin=new Thickness(0,10,0,8)});
            body.Children.Add(PolishVisuals.Text("Last preparation result",15,true));
            body.Children.Add(PolishVisuals.Text(ModelResidencyPresentation.LastPreparation(localAi.Diagnostics.Value),12,false,"Muted"));
        }
        var prepare=new Button{Content="Prepare local AI",IsEnabled=environmentObservation?.Ready==true&&CanPrepareLocalAi()&&!localAi.IsBusy&&!localAi.CompletionUncertain,Margin=new Thickness(0,8,0,6),HorizontalAlignment=HorizontalAlignment.Stretch};
        prepare.Click+=async(_,_)=>await PrepareLocalAi();body.Children.Add(prepare);
        if(localAi.IsBusy){var stop=new Button{Content="Cancel preparation",Margin=new Thickness(0,0,0,6)};stop.Click+=(_,_)=>localAi.Cancel();body.Children.Add(stop);}
        var automatic=new CheckBox{Content="Prepare local AI after environment check",IsChecked=localAi.Automatic,IsEnabled=!localAi.IsBusy,Margin=new Thickness(0,6,0,8)};automatic.SetResourceReference(Control.ForegroundProperty,"Ink");
        automatic.Checked+=(_,_)=>localAi.Automatic=true;automatic.Unchecked+=(_,_)=>localAi.Automatic=false;body.Children.Add(automatic);
        body.Children.Add(PolishVisuals.Text("Model preparation uses local RAM/VRAM and does not authorize investigations. The first answer may include loading latency; residency is an observation, not a continuous guarantee.",12,false,"Muted"));
        if(localAi.Diagnostics.HasValue)
        {
            string json=ResponseArtifacts.DiagnosticJson(new{artifactKind="LOCAL_MODEL_PREPARATION_DIAGNOSTIC_NOT_INVESTIGATION_RECEIPT",details=localAi.Diagnostics.Value});
            var details=new StackPanel();details.Children.Add(new SelectableText{Text=json,TextWrapping=TextWrapping.Wrap});var save=new Button{Content="Save JSON",HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,6,0,4)};var feedback=PolishVisuals.Text("",12,false,"Muted");
            save.Click+=(_,_)=>{string status=ResponseArtifacts.Save(json,()=>{var dialog=new Microsoft.Win32.SaveFileDialog{FileName="smith-local-ai-preparation-"+DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss")+".json",Filter="JSON files (*.json)|*.json",DefaultExt=".json",AddExtension=true,OverwritePrompt=true};return dialog.ShowDialog(this)==true?dialog.FileName:null;},(path,bytes)=>System.IO.File.WriteAllBytes(path,bytes));feedback.Text=status=="SAVED"?"Preparation diagnostic JSON saved.":status=="WRITE_FAILED"?"Could not save diagnostic JSON.":"";};
            details.Children.Add(save);details.Children.Add(feedback);var expander=new Expander{Header="Last preparation diagnostic (historical)",Content=details,IsExpanded=false};expander.SetResourceReference(Control.ForegroundProperty,"Muted");TechnicalDetails.Attach(expander,details,save);body.Children.Add(expander);
        }
    }
    void RenderReadiness()
    {
        if(environmentObservation is null)return;
        VersionFields.Children.Clear();
        VersionFields.Children.Add(new ReadinessCards(environmentObservation,(d,body)=>{
            SettingsManualProvisioning.AddActions(environmentObservation,d,body,()=>!activatingDataset&&!preparationWindowClosed&&!busy&&!importing&&!blocked&&!NaturalLanguage.IsWorking&&!NaturalLanguage.HasPendingSubmission&&!localAi.IsBusy&&!checkingEnvironment,text=>Status.Text=text);
            if(d.Id=="gemma")AddLocalAiControls(body);
            if(d.Id is "ollama" or "gemma" && d.State!="READY")
            {
                string label=d.Id=="ollama"?(d.State=="NOT_INSTALLED"?"View compatibility requirements":"Troubleshoot runtime"):"View model requirements";
                var requirements=new Expander{Header=label,Margin=new Thickness(0,8,0,10)};
                requirements.SetResourceReference(Control.ForegroundProperty,"Mint");
                requirements.Content=new SelectableText{Text=d.Id=="ollama"?
                    "Required Ollama: 0.40.2. A missing installation, a stopped or unreachable API, and an incompatible version are different states. Use the observed identity details above. Installation remains manual in this candidate; approved artifacts must be supplied and verified before installation.":
                    "Required model: "+EnvironmentReadiness.Model+". An absent model and an incompatible digest are different states. The approved identity and frozen preflight must pass before SMITH can run. Downloads and shared-model replacement are not performed by this candidate. Prepare local AI loads an already verified model into RAM/VRAM; it does not install it.",TextWrapping=TextWrapping.Wrap};body.Children.Add(requirements);
            }
            if(d.Id=="ollama"&&d.State=="INSTALLED_NOT_RUNNING")
            {
                var start=new Button{Content="Start Ollama",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,10)};
                start.Click+=async(_,_)=>{if(busy||importing||NaturalLanguage.IsWorking||checkingEnvironment)return;start.IsEnabled=false;Status.Text=await readiness.StartOllama(true);start.IsEnabled=true;};body.Children.Add(start);
            }
            string? url=d.State=="NOT_INSTALLED"?d.Id switch{"python"=>"https://www.python.org/downloads/release/python-3130/","relate"=>"https://relatedb.ai/docs/reference/project/",_=>null}:null;
            if(url is not null)
            {
                var link=new Button{Content=d.Id=="gemma"?"Official model metadata guidance":"Official setup guidance (browser)",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,10)};
                link.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception){Status.Text="Could not open official guidance. Check the default browser.";}};body.Children.Add(link);
            }
            if(d.Id=="relate"&&d.State=="NOT_INSTALLED")body.Children.Add(new SelectableText{Text="Ask the maintainer for the approved Relate 1.2.0 distribution. Do not install a newer engine."});
        }));
    }
    async Task CheckEnvironment()
    {
        if(activatingDataset||checkingEnvironment||busy||importing||NaturalLanguage.IsWorking||localAi.IsBusy)return;
        checkingEnvironment=true;busy=true;Availability();Status.Text="Checking local runtime identities without inference…";
        try
        {
            environmentObservation=await readiness.Check(python,integrationPaths?.ProductGoverned==true?integrationPaths.WorkspacePython:null);
            if(integrationPaths?.ProductGoverned==true)
            {
                modelPreflightReady=false;if(environmentObservation.Ready)await VerifyProductModel();
                UpdateProductModelReadiness();
            }
            if(environmentObservation.Ready)await localAi.Refresh();else localAi.Invalidate();
            prerequisite=JsonSerializer.SerializeToElement(new{ready=environmentObservation.Ready,pinsVerified=false,versions=environmentObservation.Dependencies.ToDictionary(d=>d.Id,d=>d.Observed),modelPreflight=modelPreflightDiagnostic,pending=new[]{"Source/snapshot admission and per-operation execution guards remain mandatory.","Clean VM / installer qualification pending."}});
            EngineDetails.Text=integrationPaths?.ProductGoverned==true?"SMITH Python 3.13.0 and Workspace Python 3.14.0 are verified independently. Component readiness, model residency and execution preflight remain distinct.":"SMITH uses Python 3.13.0. The separate managed-workspace bridge selects Python 3.14; it is not attested by this check. Runtime readiness is not snapshot or authorization admission.";
            UpdateSessionCards();Status.Text=environmentObservation.Ready?"Local runtime identities verified at this check. Execution guards still apply.":"Local environment needs attention. See Environment Readiness.";
        }
        finally{checkingEnvironment=false;busy=false;Availability();}
        if(localAi.Automatic&&environmentObservation?.Ready==true)await PrepareLocalAi();
    }
}
