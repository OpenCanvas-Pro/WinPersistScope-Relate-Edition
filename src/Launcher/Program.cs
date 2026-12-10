using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WpsLauncher;

public static class Contract
{
    public const string ManifestPin = "6bd24253aa417e3563c23a2e8084737e9c7ef350c7730f74d6f2d8024df8b86f";
    public const string EnginePin = "b04051a5c1fa2ee22b15816e05b40557dd6e56cfe268ec3088da94eb9625d071";
    public static void Need(bool condition, string message)
    { if (!condition) throw new InvalidDataException(message); }
    public static string Normal(string path)
    {
        Need(!string.IsNullOrWhiteSpace(path), "Empty path is refused.");
        Need(!path.Any(c => c < 32) && !path.Contains('"'), "Malformed path is refused.");
        string full = Path.GetFullPath(path);
        // Refuse network/device paths, alternate streams and drive-relative ambiguity.
        Need(full.Length >= 3 && char.IsAsciiLetter(full[0]) && full[1] == ':' && full[2] == '\\'
             && !full[2..].Contains(':'), "Use a normal local drive path; network/device/stream paths are refused.");
        for (string? part = full; part != null; part = Path.GetDirectoryName(part))
        {
            try { Need((File.GetAttributes(part) & FileAttributes.ReparsePoint) == 0,
                       "A reparse/junction path is refused. Use a normal local directory."); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return full;
    }
    public static bool Within(string path, string parent) => path.Equals(parent, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    public static string Child(string root, string relative)
    {
        Need(!string.IsNullOrWhiteSpace(relative) && !Path.IsPathRooted(relative) && !relative.Contains(':'), "Unsafe manifest-relative path.");
        var path = Normal(Path.Combine(root, relative));
        Need(Within(path, root) && !path.Equals(root, StringComparison.OrdinalIgnoreCase), "Manifest path escapes its directory.");
        return path;
    }
    public static string Hash(string path)
    {
        using var stream = File.OpenRead(Normal(path));
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
    public static JsonDocument ReadJson(string path)
    {
        // Accept the UTF-8 BOM produced by the original Windows PowerShell setup.
        var text = File.ReadAllText(Normal(path), Encoding.UTF8);
        var doc = JsonDocument.Parse(text);
        CheckObject(doc.RootElement);
        return doc;
    }
    static void CheckObject(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in node.EnumerateObject()) { Need(keys.Add(p.Name), "Duplicate JSON property refused."); CheckObject(p.Value); }
        }
        else if (node.ValueKind == JsonValueKind.Array) foreach (var v in node.EnumerateArray()) CheckObject(v);
    }
    public static void RequireFile(string path, string label) => Need(File.Exists(Normal(path)),
        "Missing " + label + ". Provision the exact version separately, then update runtime-paths.local.json. See docs/SETUP.md.");
    public static void RequireX64(string path, string label)
    {
        using var stream = File.OpenRead(Normal(path)); using var reader = new BinaryReader(stream);
        Need(stream.Length >= 64 && reader.ReadUInt16() == 0x5a4d, label + " is not a Windows executable.");
        stream.Position = 0x3c; int offset = reader.ReadInt32();
        Need(offset >= 64 && offset <= stream.Length - 6, "Invalid PE header.");
        stream.Position = offset;
        Need(reader.ReadUInt32() == 0x4550 && reader.ReadUInt16() == 0x8664, label + " must be Windows x64. No architecture substitution is permitted.");
    }
    public static HashSet<string> CheckRows(string root, JsonElement rows)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.EnumerateArray())
        {
            string relative = row.GetProperty("path").GetString() ?? "";
            string path = Child(root, relative);
            Need(seen.Add(path), "Duplicate manifest entry.");
            RequireFile(path, "distribution member: " + relative);
            Need(new FileInfo(path).Length == row.GetProperty("bytes").GetInt64()
                && Hash(path) == row.GetProperty("sha256").GetString(), "Integrity mismatch: " + relative + ". Stop; restore the reviewed distribution. Do not replace individual files.");
        }
        return seen;
    }
    public static void Verify(string root)
    {
        root = Normal(root);
        using var outer = ReadJson(Child(root, "ENVELOPE-MANIFEST.json"));
        Need(outer.RootElement.GetProperty("candidateManifestSha256").GetString() == ManifestPin, "Envelope candidate identity is outside the approved freeze.");
        CheckRows(root, outer.RootElement.GetProperty("files"));
        string candidate = Child(root, "candidate"), manifest = Child(candidate, "PACKAGE-MANIFEST.json");
        Need(Hash(manifest) == ManifestPin, "Frozen candidate manifest mismatch.");
        using var payload = ReadJson(manifest);
        var rows = payload.RootElement.GetProperty("files");
        Need(rows.GetArrayLength() == 109, "Frozen payload member count mismatch.");
        var expected = CheckRows(candidate, rows); expected.Add(manifest);
        var actual = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Walk(candidate);
        void Walk(string folder)
        {
            foreach (var p in Directory.EnumerateFileSystemEntries(folder))
            {
                Normal(p); // Check before descent, including otherwise unlisted directory links.
                if (Directory.Exists(p)) Walk(p); else actual.Add(p);
            }
        }
        Need(actual.SetEquals(expected), "Unexpected frozen candidate membership. Do not add dependencies or state under candidate/.");
    }
    public static string RuntimePath(string root, string value, string label)
    {
        Need(!string.IsNullOrWhiteSpace(value), "Set " + label + " in runtime-paths.local.json. See docs/SETUP.md.");
        Need(!Path.IsPathRooted(value) || Path.IsPathFullyQualified(value), "Drive-relative/root-relative runtime paths are refused.");
        string p = Path.IsPathFullyQualified(value) ? Normal(value) : Child(root, value);
        Need(!Within(p, Child(root, "candidate")), "Dependencies/state must not be placed in the frozen candidate directory.");
        return p;
    }
    public static ProcessStartInfo Prepare(string root, string configPath)
    {
        root = Normal(root); RequireFile(configPath, "runtime-paths.local.json (copy runtime-paths.example.json outside candidate/)");
        using var doc = ReadJson(configPath); var cfg = doc.RootElement;
        var allowed = new HashSet<string>(["smithPython", "workspacePython", "relate", "dotnetRoot", "stateRoot"], StringComparer.Ordinal);
        foreach (var p in cfg.EnumerateObject()) Need(allowed.Contains(p.Name) && p.Value.ValueKind == JsonValueKind.String, "Unknown or non-string runtime configuration property: " + p.Name);
        string Get(string key) => cfg.TryGetProperty(key, out var value) ? value.GetString() ?? "" : "";
        var smith = RuntimePath(root, Get("smithPython"), "smithPython");
        var workspace = RuntimePath(root, Get("workspacePython"), "workspacePython");
        var relate = RuntimePath(root, Get("relate"), "relate");
        RequireFile(smith, "Python SMITH Runtime 3.13.0 x64"); RequireFile(workspace, "Python Workspace Runtime 3.14.0 x64"); RequireFile(relate, "Relate 1.2.0 approved Windows executable");
        RequireX64(smith, "Python SMITH"); RequireX64(workspace, "Python Workspace"); RequireX64(relate, "Relate");
        Need(FileVersionInfo.GetVersionInfo(smith).ProductVersion == "3.13.0", "Python SMITH executable must report ProductVersion 3.13.0. No version substitution is permitted.");
        Need(FileVersionInfo.GetVersionInfo(workspace).ProductVersion == "3.14.0", "Python Workspace executable must report ProductVersion 3.14.0. No version substitution is permitted.");
        Need(Hash(relate) == EnginePin, "Relate bytes do not match the approved 1.2.0 identity. Do not use latest.");
        string dotnet = Get("dotnetRoot").Length > 0 ? RuntimePath(root, Get("dotnetRoot"), "dotnetRoot") : Normal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet"));
        var host = Normal(Path.Combine(dotnet, "dotnet.exe")); RequireFile(host, ".NET x64 host"); RequireX64(host, ".NET host");
        foreach (var framework in new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" })
            Need(Directory.Exists(Normal(Path.Combine(dotnet, "shared", framework, "10.0.16"))), ".NET 10 Desktop Runtime 10.0.16 x64 is required. Install the reviewed official artifact separately; no installer was started.");
        string state = Get("stateRoot").Length > 0 ? RuntimePath(root, Get("stateRoot"), "stateRoot")
            : Normal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinPersistScope", "RelateEdition", "checkpoint-d"));
        Need(!Within(state, root), "Writable state must be outside the entire distribution envelope.");
        var start = new ProcessStartInfo(Child(root, "candidate/WinPersistScope.RelatePreview.exe"))
        { WorkingDirectory = Child(root, "candidate"), UseShellExecute = false };
        foreach (string arg in new[] { "--integrated-candidate", "--checkpoint-d", "--smith-python", smith, "--workspace-python", workspace, "--relate", relate, "--state", state }) start.ArgumentList.Add(arg);
        start.Environment["DOTNET_ROOT_X64"] = dotnet; start.Environment["DOTNET_ROOT"] = dotnet;
        start.Environment["PYTHONDONTWRITEBYTECODE"] = "1";
        return start;
    }
}

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            bool verifyOnly = false, validateOnly = false; string? config = null;
            for (int i = 0; i < args.Length; i++)
                switch (args[i])
                {
                    case "--verify-envelope-only": verifyOnly = true; break;
                    case "--validate-only": validateOnly = true; break;
                    case "--runtime-config" when config == null && i + 1 < args.Length: config = args[++i]; break;
                    default: throw new ArgumentException("Unsupported argument. Use --verify-envelope-only, --validate-only or --runtime-config <file>.");
                }
            string root = Contract.Normal(AppContext.BaseDirectory);
            Console.WriteLine("Verifying local distribution files; no network, runtime process or model check.");
            Contract.Verify(root);
            Console.WriteLine("PASS: exact frozen candidate and envelope members match. Compare the ZIP SHA-256 with the separate receipt.");
            if (verifyOnly) return 0;
            var start = Contract.Prepare(root, config == null ? Path.Combine(root, "runtime-paths.local.json") : Contract.Normal(config));
            Console.WriteLine("Prerequisite file/version validation passed. Imports and readiness require explicit later Settings actions.");
            if (validateOnly) return 0;
            using var child = Process.Start(start) ?? throw new IOException("Windows did not return an application process.");
            Console.WriteLine($"Application process started: {child.Id}. This is not proof of successful application startup or shutdown.");
            return 0;
        }
        catch (Exception ex)
        {
            string text = "Launch stopped: " + ex.Message + "\nSee docs/SETUP.md and docs/TROUBLESHOOTING.md. No installation/download or retry was attempted.";
            Console.Error.WriteLine(text);
            // Preserve actionable failures when opened from Explorer, without elevation or a shell.
            if (OperatingSystem.IsWindows() && !Console.IsErrorRedirected) NativeError(text);
            return 1;
        }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "MessageBoxW")]
    static extern int MessageBox(nint parent, string text, string caption, uint type);
    static void NativeError(string text) => MessageBox(0, text, "WinPersistScope — launch stopped", 0x10);
}
