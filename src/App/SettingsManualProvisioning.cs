using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace RelatePreview;

internal sealed record ManualAcquisitionHint(string Label,Uri Destination,string Guidance,string Verification,string? Command=null);
internal interface IManualAcquisitionEffects
{
    void Open(Uri destination);
    void Copy(string command);
}
internal sealed class ManualAcquisitionEffects:IManualAcquisitionEffects
{
    public void Open(Uri destination)
    {
        if(!SettingsManualProvisioning.AllowedDestination(destination))throw new InvalidOperationException("Acquisition destination is not reviewed.");
        Process.Start(new ProcessStartInfo(destination.AbsoluteUri){UseShellExecute=true});
    }
    public void Copy(string command)
    {
        if(command!=SettingsManualProvisioning.GemmaCommand)throw new InvalidOperationException("Acquisition command is not reviewed.");
        Clipboard.SetText(command);
    }
}
internal static class SettingsManualProvisioning
{
    internal const string OllamaVersion="0.40.2";
    internal const string OllamaSha256="e29ad1d5063dd4b54b2492d9b00adab2cff9621bfa654b6c92aa8d6f1fdfe7fc";
    internal const string GemmaCommand="ollama pull gemma4:e4b-it-q4_K_M";
    internal static readonly Uri OllamaRelease=new("https://github.com/ollama/ollama/releases/tag/v0.40.2");
    internal static readonly Uri GemmaReference=new("https://ollama.com/library/gemma4:e4b-it-q4_K_M");
    internal static bool AllowedDestination(Uri uri)=>uri.IsAbsoluteUri&&uri.Scheme==Uri.UriSchemeHttps
        &&(uri.AbsoluteUri==OllamaRelease.AbsoluteUri||uri.AbsoluteUri==GemmaReference.AbsoluteUri);
    internal static ManualAcquisitionHint? Describe(ReadinessObservation? observation,string role)
    {
        if(observation is null||observation.CheckedAt==DateTimeOffset.MinValue)return null;
        var rows=observation.Dependencies;
        if(rows.GroupBy(d=>d.Id).Any(g=>g.Count()!=1))return null;
        if(new[]{"python","workspace-python","relate"}.Any(id=>!rows.Any(d=>d.Id==id&&d.State=="READY")))return null;
        var ollama=rows.SingleOrDefault(d=>d.Id=="ollama");var gemma=rows.SingleOrDefault(d=>d.Id=="gemma");
        if(role=="ollama"&&ollama?.InstallationDiscovery=="ABSENT"&&ollama.LocalApiObservation=="UNAVAILABLE")return new("Download Ollama",OllamaRelease,
            "Optional local AI · Ollama 0.40.2. Opens the official release in your browser. Setup is user-controlled; check the environment again afterwards.",
            "Reviewed Windows x64 archive: ollama-windows-amd64.zip (1.47 GB). This is a ZIP, not a qualified installer EXE. Keep its libraries and notices in a separate user-owned installation directory; do not replace an existing installation.\n\nExpected ZIP SHA-256: "+OllamaSha256+
            "\n\nVerify the downloaded ZIP in PowerShell:\nGet-FileHash -LiteralPath .\\ollama-windows-amd64.zip -Algorithm SHA256\nCompare the full hash before extracting. Use only version 0.40.2. The application does not download, extract or install it.");
        if(role=="gemma"&&ollama?.State=="READY"&&gemma?.State=="MODEL_NOT_AVAILABLE")return new("Get Gemma 4",GemmaReference,
            "Required model: "+EnvironmentReadiness.Model+". Acquisition is manual. Copy the reviewed command, run it yourself, then check the environment again.",
            "Expected model digest: sha256:"+EnvironmentReadiness.Digest+
            "\n\nThe exact tag was verified against this digest; a registry tag can change. A different digest or profile must remain blocked. Do not replace a mismatched existing model or use the generic gemma4 tag.\n\nThe full frozen model preflight still applies. Historical Modelfile paths may prevent admission on another installation; stop and retain the diagnostic rather than changing model metadata. Downloading does not mean ready, preparation does not authorize an investigation, and this application never runs the acquisition command.",GemmaCommand);
        return null;
    }
    internal static void AddActions(ReadinessObservation? observation,DependencyReadiness dependency,StackPanel body,
        Func<bool> canAct,Action<string> status,IManualAcquisitionEffects? effects=null)
    {
        if(dependency.Id=="ollama"&&observation is not null&&observation.CheckedAt!=DateTimeOffset.MinValue)
        {
            body.Children.Add(PolishVisuals.Text("Installation discovery: "+dependency.InstallationDiscovery+". "+dependency.DiscoveryDetail,12,false,"Muted"));
            if(dependency.InstallationDiscovery=="UNKNOWN"||dependency.LocalApiObservation=="UNEXPECTED_RESPONSE"||dependency.InstallationDiscovery=="ABSENT"&&dependency.LocalApiObservation=="RESPONSE_RECEIVED")
                body.Children.Add(PolishVisuals.Text("Review installation locations and local API diagnostics, then check again. No installation or readiness is assumed.",12,false,"Muted"));
        }
        var hint=Describe(observation,dependency.Id);if(hint is null)return;
        effects??=new ManualAcquisitionEffects();
        body.Children.Add(PolishVisuals.Text(hint.Guidance,12,false,"Muted"));
        var feedback=PolishVisuals.Text("",12,false,"Muted");feedback.Margin=new Thickness(0,4,0,6);
        var download=new Button{Content=hint.Label,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,6),IsEnabled=canAct()};
        download.SetResourceReference(FrameworkElement.StyleProperty,"PrimaryButton");AutomationProperties.SetName(download,hint.Label);
        AutomationProperties.SetAutomationId(download,dependency.Id=="ollama"?"ManualDownloadOllama":"ManualGetGemma4");
        void Say(string text){feedback.Text=text;status(text);}
        download.Click+=(_,_)=>{
            if(!canAct()){Say("Finish the current operation before opening acquisition guidance.");return;}
            try{effects.Open(hint.Destination);Say("Browser navigation requested. Complete setup manually, then select Check local environment. No verification or installation was started here.");}
            catch(Exception e) when(e is System.ComponentModel.Win32Exception or InvalidOperationException or System.IO.IOException or System.Security.SecurityException)
            {Say("Could not open the official acquisition page. Open the reviewed HTTPS address in the details below using your browser.");}
        };
        body.Children.Add(download);
        var details=new StackPanel();details.Children.Add(new SelectableText{Text=hint.Destination.AbsoluteUri+"\n\n"+hint.Verification,TextWrapping=TextWrapping.Wrap});
        if(hint.Command is not null)
        {
            details.Children.Add(new SelectableText{Text=hint.Command,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,6)});
            var copy=new Button{Content="Copy command",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,6),IsEnabled=canAct()};
            AutomationProperties.SetName(copy,"Copy Gemma 4 acquisition command");AutomationProperties.SetAutomationId(copy,"ManualCopyGemmaCommand");
            copy.Click+=(_,_)=>{
                if(!canAct()){Say("Finish the current operation before copying acquisition guidance.");return;}
                try{effects.Copy(hint.Command);Say("Acquisition command copied. It was not executed. Run it yourself, then check the environment again.");}
                catch(Exception e) when(e is System.Runtime.InteropServices.ExternalException or System.Threading.ThreadStateException or InvalidOperationException)
                {Say("Could not copy the command. Select the reviewed command text and copy it manually; nothing was executed.");}
            };
            details.Children.Add(copy);
        }
        var expander=new Expander{Header="Manual setup and verification",Content=details,Margin=new Thickness(0,3,0,6)};
        expander.SetResourceReference(Control.ForegroundProperty,"Muted");body.Children.Add(expander);body.Children.Add(feedback);
    }
}
