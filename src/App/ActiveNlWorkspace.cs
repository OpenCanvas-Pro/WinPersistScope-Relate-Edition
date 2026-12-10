using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
namespace RelatePreview;

public partial class MainWindow
{
    readonly HashSet<string> recordedOpposingChecks = new(StringComparer.Ordinal);
    string? recordedOpposingSnapshot;
    JsonElement ReadQualifiedActiveNlGraph()=>ReadQualifiedActiveNlState().GetProperty("graph").Clone();
    JsonElement ReadQualifiedActiveNlState()
    {
            if(integrationPaths is not null)return ReadIntegratedActiveState();
            string Managed(string path, string parent)
            {
                string full = Path.GetFullPath(path), allowed = Path.GetFullPath(parent) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("WORKSPACE_PATH_BLOCKED");
                for (string? part = full; part != null; part = Path.GetDirectoryName(part))
                    if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("WORKSPACE_LINK_BLOCKED");
                return full;
            }
            JsonDocument Read(string path)
            {
                using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (f.Length > 1048576) throw new InvalidDataException("WORKSPACE_TOO_LARGE");
                return JsonDocument.Parse(f, new JsonDocumentOptions { MaxDepth = 40 });
            }
            string local = Path.Combine(root, ".local");
            using var config = Read(Managed(profile, local));
            string work = Managed(config.RootElement.GetProperty("workRoot").GetString()!, local);
            using var active = Read(Managed(Path.Combine(work, "active.json"), work));
            var a = active.RootElement; var snapshot = a.GetProperty("snapshot");
            if (snapshot.GetProperty("corpus_id").GetString() != "wps-known-synthetic-g02") throw new InvalidDataException("DATASET_NOT_SUPPORTED");
            string engine = Managed(a.GetProperty("engine").GetString()!, work);
            string db = Managed(Path.Combine(engine, "RELATE-LAB-004-G02-ADVERSARIAL", "output", "evidence-g02-adversarial.rl"), engine);
            using var input = new FileStream(db, FileMode.Open, FileAccess.Read, FileShare.Read);
            string hash = Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
            if (hash != snapshot.GetProperty("snapshot_sha256").GetString() || hash != a.GetProperty("graph").GetProperty("snapshotSha256").GetString()) throw new InvalidDataException("ACTIVE_SNAPSHOT_HASH_CHANGED");
        var admittedGraph=a.GetProperty("graph");
        if(SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(admittedGraph.GetProperty("nodes")))!="ef704756ab378d8689d2361d98b06236176d8a8d2c58683fd4cd4ef8acf9de4f"||SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(admittedGraph.GetProperty("edges")))!="421875e14539d48b2d4605a2eb650ffad2fb23824b92e3d3adb2aeeaf2ed90e0")throw new InvalidDataException("G02_INDEX_NOT_QUALIFIED");
        return JsonSerializer.SerializeToElement(new{snapshot=snapshot.Clone(),graph=admittedGraph.Clone()});
    }
    void InitializeRecordedOpposingContext(JsonElement admittedGraph)
    {
        recordedOpposingChecks.Clear();recordedOpposingSnapshot=null;
            var checks = admittedGraph.GetProperty("nodes").EnumerateArray()
                .Where(n => n.GetProperty("props").TryGetProperty("check_name", out _) && n.GetProperty("props").TryGetProperty("status", out _))
                .GroupBy(n => n.GetProperty("props").GetProperty("check_name").GetString());
            foreach (var group in checks)
            {
                var pair = group.Where(n => n.GetProperty("props").GetProperty("status").GetString() is "ObservedTrue" or "ObservedFalse").ToArray();
                if (pair.Select(n => n.GetProperty("props").GetProperty("status").GetString()).ToHashSet().SetEquals(new[] { "ObservedTrue", "ObservedFalse" }))
                    foreach (var n in pair) recordedOpposingChecks.Add(n.GetProperty("id").GetString()!);
            }
        recordedOpposingSnapshot=admittedGraph.GetProperty("snapshotSha256").GetString();
    }
    // Operational entry point: load only the managed ACTIVE workspace, never a UI vector.
    public void LoadActiveNlWorkspace()
    {
        try
        {
            var qualifiedGraph = ReadQualifiedActiveNlGraph();
            ClearGuidanceContext(); guidanceVectorPreview = false; offlineGraphPreview = false;
            graph = qualifiedGraph;
            InitializeRecordedOpposingContext(graph);
            RadialCenter.ItemsSource = graph.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("id").GetString()!).OrderBy(x => x).ToArray();
            CategoryFilter.ItemsSource = new[] { "All categories" }.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n => n.GetProperty("labels").EnumerateArray().Select(l => l.GetString()!)).Distinct()).ToArray();
            CategoryFilter.SelectedIndex = 0; GraphMode.SelectedIndex = 0; Tabs.SelectedIndex = 2;
            GraphLayout.SelectedIndex = 1; RadialCenter.SelectedItem = "ADV-HUB";
            DrawGraph(); UpdateSessionCards(); UpdateLayout(); ResetGraph(this, new RoutedEventArgs()); Availability();
            Title = "WinPersistScope — active G02 workspace | Experimental NL";
            Status.Text = "Active workspace · Review and opposing recorded observations · no fresh S07 admission. NL available with explicit query approval.";
            NaturalLanguage.SetWorkspaceNotice("Active full graph · recorded Review/Conflict context. Interpretation uses Gemma 4; retrieval requires separate approval.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            offlineGraphPreview = true;
            Status.Text = "Active NL workspace blocked: missing, inconsistent or unsupported managed snapshot. No backend started.";
            NaturalLanguage.SetWorkspaceNotice(Status.Text);
        }
    }
}
