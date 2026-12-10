using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
namespace RelatePreview;

internal sealed record BundledDataset(string Id, string Folder, string Name, string Description, bool Guided, JsonElement Entry);
internal sealed record VerifiedDataset(BundledDataset Dataset, string Engine, JsonElement Active);
internal sealed class BundledDatasetRegistry
{
    internal const string RegistrySha = "6918402bc52b013a5eeb18085967e10b0d438e8e956e57ad0e083c733b40da7c";
    internal const string BaseLibrarySha = "b09bd08a8e7efd42ed46ef3fa2737465deebdcbbac106fdb75ab0f24b685c640";
    internal const string VariantLibrarySha = "d54ed6a19fe9252ef4f91876292edf6446a84dc009f28e55befb90c3d7889d34";
    readonly string resources;
    internal IReadOnlyList<BundledDataset> Datasets { get; }
    internal BundledDatasetRegistry(string resources)
    {
        this.resources = resources;
        string path = SafePath.Child(resources, "contracts/corpus-identities.json");
        CheckHash(path, RegistrySha); var entries = SafePath.ReadJson(path).GetProperty("corpora").EnumerateArray().ToArray();
        if(entries.Length != 2) throw new IOException("Fixed registry required.");
        Datasets = entries.Select((e,i) => new BundledDataset(e.GetProperty("snapshot").GetProperty("corpus_id").GetString()!, i == 0 ? "g02-rev55" : "g02-var-01-rev1", i == 0 ? "G02 — Reference Synthetic Corpus" : "G02-VAR-01 — Controlled Structural Variation", i == 0 ? "Reference synthetic persistence evidence and controlled adversarial cases." : "Experimental synthetic structural variation; historical directional limitations remain.", i == 0, e.Clone())).ToArray();
    }
    internal static string Hash(string path)
    { SafePath.NoLinks(path); using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    internal static void CheckHash(string path, string expected) { if(Hash(path) != expected) throw new IOException("Artifact integrity mismatch: " + Path.GetFileName(path)); }
    internal VerifiedDataset Verify(string id)
    {
        var dataset = Datasets.SingleOrDefault(d => d.Id == id) ?? throw new IOException("Dataset outside fixed allowlist.");
        string folder = SafePath.Child(resources, "datasets/" + dataset.Folder);
        var active = SafePath.ReadJson(SafePath.Child(folder, "active.json"));
        VerifyActive(active, dataset, folder); return new(dataset, folder, active);
    }
    internal void VerifyActive(JsonElement active, BundledDataset dataset, string engine)
    {
        var entry = dataset.Entry; var snap = active.GetProperty("snapshot"); var graph = active.GetProperty("graph");
        if(!JsonElement.DeepEquals(entry.GetProperty("snapshot"), snap) || graph.GetProperty("snapshotSha256").GetString() != snap.GetProperty("snapshot_sha256").GetString()) throw new IOException("Corpus identity mismatch.");
        foreach(string field in new[]{"nodes","edges"})
            if(SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(graph.GetProperty(field))) != entry.GetProperty(field + "Sha256").GetString()) throw new IOException("Corpus index mismatch.");
        if(graph.GetProperty("nodes").GetArrayLength()!=entry.GetProperty("nodeCount").GetInt32() || graph.GetProperty("edges").GetArrayLength()!=entry.GetProperty("edgeCount").GetInt32()) throw new IOException("Corpus cardinality mismatch.");
        foreach(var p in entry.GetProperty("paths").EnumerateObject()) CheckHash(SafePath.Child(engine, p.Value.GetString()!), entry.GetProperty("fileHashes").GetProperty(p.Name).GetString()!);
        var docs = SafePath.ReadJson(SafePath.Child(engine, entry.GetProperty("paths").GetProperty("manifest").GetString()!)).GetProperty("documents");
        if(docs.EnumerateObject().Count()!=2 || docs.GetProperty("wps-report").GetString()!=entry.GetProperty("fileHashes").GetProperty("report").GetString() || docs.GetProperty("g02-supplement").GetString()!=entry.GetProperty("fileHashes").GetProperty("supplement").GetString()) throw new IOException("Mixed corpus documents.");
        CheckHash(SafePath.Child(resources,"contracts/CANONICAL-CATALOG.json"),snap.GetProperty("catalog_sha256").GetString()!);
        CheckHash(SafePath.Child(resources,"relate-preview/bridge/"+(dataset.Guided?"query-library-v0.1.json":"query-library-g02-var-01.json")),dataset.Guided?BaseLibrarySha:VariantLibrarySha);
    }
}
