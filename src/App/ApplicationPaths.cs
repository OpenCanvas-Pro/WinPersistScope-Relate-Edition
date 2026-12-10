using System.Diagnostics;
using System.IO;
using System.Text.Json;
namespace RelatePreview;

// Product paths are explicit. Developer runtime overrides never imply private-runtime qualification.
internal sealed class ApplicationPaths
{
    internal string Base { get; }
    internal string Resources { get; }
    internal string State { get; }
    internal string SmithPython { get; }
    internal string WorkspacePython { get; }
    internal string Relate { get; }
    internal bool ProductGoverned {get;}
    readonly Dictionary<string,string> runtimePins=new(StringComparer.OrdinalIgnoreCase);
    internal ApplicationPaths(string appBase, string? state = null, string? smithPython = null, string? workspacePython = null, string? relate = null,bool productGoverned=false)
    {
        Base = Path.GetFullPath(appBase); Resources = SafePath.Child(Base, "resources");
        ProductGoverned=productGoverned;
        State = Path.GetFullPath(state ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinPersistScope", "RelateEdition",productGoverned?"checkpoint-c":"checkpoint-b"));
        if (State.Equals(Base, StringComparison.OrdinalIgnoreCase) || State.StartsWith(Base + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Writable state must be outside immutable application resources.");
        SafePath.NoLinks(State);Directory.CreateDirectory(State);SafePath.NoLinks(State);
        SmithPython = Runtime(smithPython, "runtimes/python313/python.exe");
        WorkspacePython = Runtime(workspacePython, "runtimes/python314/python.exe");
        Relate = Runtime(relate, "runtimes/relate/relate.exe");
    }
    string Runtime(string? explicitPath, string relative)
    {
        if (explicitPath is not null && !Path.IsPathFullyQualified(explicitPath)) throw new IOException("Runtime overrides must be absolute.");
        string path = explicitPath ?? SafePath.Child(Base, relative); SafePath.NoLinks(path);
        if(File.Exists(path))runtimePins[path]=BundledDatasetRegistry.Hash(path);
        return path;
    }
    internal void Configure(ProcessStartInfo process, string generation)
    {
        string executable=Path.GetFullPath(process.FileName);
        string expected=executable.Equals(SmithPython,StringComparison.OrdinalIgnoreCase)?"3.13.0":executable.Equals(WorkspacePython,StringComparison.OrdinalIgnoreCase)?"3.14.0":throw new IOException("Unknown Python role.");
        if(!runtimePins.TryGetValue(executable,out var pin)||BundledDatasetRegistry.Hash(executable)!=pin||FileVersionInfo.GetVersionInfo(executable).ProductVersion!=expected)throw new IOException("Python role missing, changed or incompatible.");
        if(!runtimePins.TryGetValue(Relate,out var enginePin)||BundledDatasetRegistry.Hash(Relate)!=enginePin||enginePin!="b04051a5c1fa2ee22b15816e05b40557dd6e56cfe268ec3088da94eb9625d071")throw new IOException("Relate executable missing, changed or outside approved identity.");
        process.Environment["WPS_PRODUCT_RESOURCES"] = Resources;
        process.Environment["WPS_PRODUCT_STATE"] = State;
        process.Environment["WPS_PRODUCT_GENERATION"] = generation;
        if(ProductGoverned)process.Environment["WPS_PRODUCT_OPERATIONAL_MODE"]="PRODUCT_GOVERNED_READ_ONLY";
        process.Environment["WPS_RELATE_EXECUTABLE"] = Relate;
        process.Environment["PYTHONNOUSERSITE"] = "1";
        process.Environment["PYTHONUTF8"] = "1";
        // Frozen readers still use the CLI name: only the explicitly resolved directory is admitted.
        process.Environment["PATH"] = Path.GetDirectoryName(Relate) + Path.PathSeparator + Environment.GetFolderPath(Environment.SpecialFolder.System);
    }
}

internal static class SafePath
{
    internal static string Child(string parent, string relative)
    {
        if (Path.IsPathRooted(relative) || relative.Contains(':')) throw new IOException("Absolute resource path refused.");
        string full = Path.GetFullPath(Path.Combine(parent, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Resource path escape refused.");
        NoLinks(full); return full;
    }
    internal static void NoLinks(string full)
    {
        for (string? part = Path.GetFullPath(full); part is not null; part = Path.GetDirectoryName(part))
            if ((File.Exists(part) || Directory.Exists(part)) && (File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) throw new IOException("Reparse resource refused.");
    }
    internal static void AtomicJson(string path, object value)
    {
        NoLinks(path); string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        { JsonSerializer.Serialize(file, value); file.Flush(true); }
        File.Move(temp, path, true);
    }
    internal static JsonElement ReadJson(string path, int limit = 1048576)
    {
        NoLinks(path); using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > limit) throw new IOException("Resource size exceeded.");
        using var doc = JsonDocument.Parse(file, new JsonDocumentOptions { MaxDepth = 40 });
        void Unique(JsonElement value)
        {
            if(value.ValueKind == JsonValueKind.Object) { var names = new HashSet<string>(StringComparer.Ordinal); foreach(var p in value.EnumerateObject()) { if(!names.Add(p.Name)) throw new IOException("Duplicate JSON field."); Unique(p.Value); } }
            if(value.ValueKind == JsonValueKind.Array) foreach(var item in value.EnumerateArray()) Unique(item);
        }
        Unique(doc.RootElement); return doc.RootElement.Clone();
    }
}
