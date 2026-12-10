using System.Diagnostics;
using System.IO;
namespace RelatePreview;

// Infrastructure only. No installer catalog is trusted until its payload identity is reviewed.
internal sealed record DependencyInstaller(string Role,string Version,string Payload,string Sha256,string[] Arguments);
internal sealed class AssistedDependencyInstallation
{
    static readonly Dictionary<string,string> Required=new(){{"smith-python","3.13.0"},{"workspace-python","3.14.0"},{"relate","1.2.0"},{"ollama","0.40.2"}};
    readonly IReadOnlyDictionary<string,DependencyInstaller> approved;
    internal AssistedDependencyInstallation(IReadOnlyDictionary<string,DependencyInstaller> approvedCatalog)=>approved=approvedCatalog;
    internal DependencyInstaller Preview(string role)
    {
        if(!Required.TryGetValue(role,out var version)||!approved.TryGetValue(role,out var installer)||installer.Role!=role||installer.Version!=version)throw new IOException("No approved installation payload for this exact role/version. Existing software is not modified.");
        if(!Path.IsPathFullyQualified(installer.Payload)||!System.Text.RegularExpressions.Regex.IsMatch(installer.Sha256,"^[a-f0-9]{64}$"))throw new IOException("Installer identity invalid.");
        SafePath.NoLinks(installer.Payload);if(BundledDatasetRegistry.Hash(installer.Payload)!=installer.Sha256)throw new IOException("Installer bytes changed.");return installer;
    }
    internal Process? Install(string role,bool explicitUserAction,Action<DependencyInstaller> recordIntent)
    {
        if(!explicitUserAction)throw new InvalidOperationException("Installation requires an explicit user action after preview.");
        var installer=Preview(role);recordIntent(installer);installer=Preview(role);
        var start=new ProcessStartInfo(installer.Payload){UseShellExecute=false,CreateNoWindow=true};foreach(string arg in installer.Arguments)start.ArgumentList.Add(arg);
        return Process.Start(start); // Only an explicitly selected, byte-verified approved payload.
    }
}
