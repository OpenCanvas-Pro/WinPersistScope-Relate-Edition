using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

public sealed record ArchivedS03View(string RunId, string RequestId, string ContextId, string Reason, string Origin, string Pointer, string Snapshot, string Publication);

// Local archive consistency only. Never reconstructs host authority or invokes a backend.
public sealed class ArchivedS03Evidence(string repositoryRoot)
{
    const string Snapshot = "365d768a96ae5f95ff2e657e61a96966f0cc909adee7a1fa3228a92276d90ba7";
    const string SnapshotId = "snapshot-c40c7f98ad0a414fa93285db043193bb";
    const string Query = "29baabea654b70670f1e30a2f983d0e8877057b4bfc0a512c74f15c6c2f7bbcb";
    const string QueryFile = "32f867e781239d1f92a0638fe112458f28d20dba433773bc680ef658d3863ee8";
    readonly string root = Path.GetFullPath(Path.Combine(repositoryRoot, ".local", "relate-r3-b1-s03"));
    static readonly string[] Limits = ["SYNTHETIC_ONLY", "ROW_LIMIT_8", "NOT_MALWARE_VERDICT"];
    static void Need(bool ok) { if (!ok) throw new InvalidDataException("ARCHIVE_BINDING_OR_DECISION_MISMATCH"); }
    static string S(JsonElement e, string key) => e.GetProperty(key).GetString() ?? throw new InvalidDataException("ARCHIVE_FIELD_REQUIRED");
    static string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    public static bool ValidRunId(string id) => Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,79}\z", RegexOptions.CultureInvariant);
    static void NoLinks(string path)
    {
        for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("ARCHIVE_REPARSE_POINT_BLOCKED");
    }
    byte[] Read(string path, int max)
    {
        NoLinks(path);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > max) throw new InvalidDataException("ARCHIVE_FILE_TOO_LARGE");
        using var bytes = new MemoryStream(); stream.CopyTo(bytes);
        if (bytes.Length > max) throw new InvalidDataException("ARCHIVE_FILE_TOO_LARGE");
        return bytes.ToArray();
    }
    JsonDocument Verified(string directory, string name)
    {
        byte[] raw = Read(Path.Combine(directory, name), 1048576);
        string expected = Encoding.UTF8.GetString(Read(Path.Combine(directory, name + ".sha256"), 128)).Trim();
        Need(Regex.IsMatch(expected, "\\A[a-f0-9]{64}\\z") && Hash(raw) == expected);
        var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 40 });
        try { Unique(doc.RootElement); return doc; } catch { doc.Dispose(); throw; }
    }
    static void Unique(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in e.EnumerateObject()) { Need(keys.Add(p.Name)); Unique(p.Value); }
        }
        else if (e.ValueKind == JsonValueKind.Array) foreach (var child in e.EnumerateArray()) Unique(child);
    }
    // Same canonical ordering/separators as the admitted Python artifacts (fixed G02).
    static byte[] Canonical(JsonElement e)
    {
        using var bytes = new MemoryStream();
        using (var writer = new Utf8JsonWriter(bytes, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) Write(e, writer);
        return bytes.ToArray();
    }
    static void Write(JsonElement e, Utf8JsonWriter w)
    {
        if (e.ValueKind == JsonValueKind.Object)
        { w.WriteStartObject(); foreach (var p in e.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal)) { w.WritePropertyName(p.Name); Write(p.Value, w); } w.WriteEndObject(); }
        else if (e.ValueKind == JsonValueKind.Array) { w.WriteStartArray(); foreach (var v in e.EnumerateArray()) Write(v, w); w.WriteEndArray(); }
        else e.WriteTo(w);
    }
    static bool Equal(JsonElement a, JsonElement b) => Canonical(a).AsSpan().SequenceEqual(Canonical(b));
    public ArchivedS03View Load(string runId)
    {
        if (!ValidRunId(runId)) throw new InvalidDataException("INVALID_RUN_ID");
        string directory = Path.GetFullPath(Path.Combine(root, runId));
        Need(directory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        NoLinks(directory);
        // These are the ONLY archive files read. Never open authorization/ticket/key files.
        using var sd = Verified(directory, "summary.json"); using var gd = Verified(directory, "guard.json");
        using var td = Verified(directory, "typed-response.json"); using var cd = Verified(directory, "context.json");
        var summary = sd.RootElement; var guard = gd.RootElement; var typed = td.RootElement; var context = cd.RootElement;
        foreach (string k in new[] { "status", "publication", "context", "generation", "guard" }) Need(S(summary, k) == "PASS");
        Need(S(summary, "retrieval") == "RETURNED" && !summary.TryGetProperty("error", out _));
        Need(S(context, "protocol") == "wps.relate.qualified-semantic-context/0.2.0" && S(context, "origin") == "NEW_HOST_PUBLICATION_LIVE_READ_ONLY");
        Need(S(context, "subjectId") == "E-0002" && S(context, "contractId") == "S03" && S(context, "requestId") == runId + "-S03");
        Need(S(context, "snapshotSha256") == Snapshot && S(context, "snapshotId") == SnapshotId && S(context, "queryFileSha256") == QueryFile);
        Need(S(typed, "model") == "gemma4:e4b-it-q4_K_M" && S(typed, "digest") == "dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c");
        var response = typed.GetProperty("response"); var provenance = context.GetProperty("provenance"); var request = context.GetProperty("request");
        var binding = context.GetProperty("binding");
        Need(Equal(request, provenance.GetProperty("request")) && Equal(binding, request.GetProperty("authorization").GetProperty("binding")));
        foreach (string k in new[] { "requestId", "contractId", "snapshotId", "snapshotSha256" }) { Need(S(response, k) == S(context, k)); Need(S(binding, k) == S(context, k)); }
        Need(S(request, "requestId") == runId + "-S03" && S(request.GetProperty("intent"), "contractId") == "S03" && S(binding, "operation") == "investigate_guided");
        Need(S(binding, "corpusId") == "wps-known-synthetic-g02" && binding.GetProperty("activeRevision").GetInt32() == 49);
        Need(S(binding, "catalogSha256") == "26be6929adc6d710397f826f53f2a6b06c9f864ebd2055f79dd8ce7254bb7f61" && S(binding, "manifestSha256") == "04d3e6a4e49f70c084647ab47849853a07fe253487948155b4b6c4708a67b7e3");
        string publication = Hash(Canonical(provenance));
        Need(S(context, "publicationSha256") == publication && S(guard, "publicationSha256") == publication && S(context, "contextId") == S(guard, "contextId") && Guid.TryParseExact(S(context, "contextId"), "N", out _));
        Need(S(guard, "protocol") == "wps.relate.qualified-semantic-guard/0.2.0" && S(guard, "backendExecution") == "LIVE_READ_ONLY" && guard.GetProperty("promote").GetBoolean() && guard.GetProperty("individualClaimsSupported").GetBoolean() && S(guard, "sufficiency") == "SUFFICIENT");
        Need(S(response, "protocol") == "wps.relate.semantic-response/0.1.0" && S(response, "state") == "LIMITED_ANSWER");
        Need(!response.TryGetProperty("unverifiedNarrative", out var narrative) || narrative.ValueKind == JsonValueKind.Null || narrative.GetString() == "");
        var limits = response.GetProperty("limitations").EnumerateArray().Select(v => v.GetString() ?? throw new InvalidDataException("ARCHIVE_LIMIT_REQUIRED")).ToArray();
        Need(limits.Length == 3 && Limits.ToHashSet().SetEquals(limits));
        var layer = guard.GetProperty("claimLayer"); Need(S(layer, "decision") == "ACCEPT_TYPED_ONLY" && S(layer, "validatedState") == "LIMITED_ANSWER" && layer.GetProperty("promote").GetBoolean() && !layer.GetProperty("freeNarrativePromoted").GetBoolean());
        var obligations = guard.GetProperty("obligations").EnumerateArray().ToArray();
        Need(obligations.Length == 4 && obligations.All(o => o.GetProperty("satisfied").GetBoolean()) && new[] { "RATIONALE_PRESENT", "ORIGIN_PRESENT", "RATIONALE_ORIGIN_LINKED", "RECORDED_TRACE_LOCATOR_AVAILABLE" }.ToHashSet().SetEquals(obligations.Select(o => S(o, "id"))) && guard.GetProperty("missingObligations").GetArrayLength() == 0);
        var integ = provenance.GetProperty("integrity");
        Need(S(integ, "backendExecution") == "LIVE_READ_ONLY" && S(integ, "custodyPhase") == "R3_B1_S03_LIVE_HOST_ADMITTED" && integ.GetProperty("integrity_failure").ValueKind == JsonValueKind.Null && integ.GetProperty("database_hashes_equal").GetBoolean());
        Need(S(integ, "database_sha256_before") == Snapshot && S(integ, "database_sha256_after") == Snapshot);
        Need(S(integ, "original_sha256_before") == S(integ, "original_sha256_after"));
        var graphChecks = integ.GetProperty("graph_checks").EnumerateArray().ToArray();
        Need(graphChecks.Length == 2 && S(graphChecks[0], "phase") == "before" && S(graphChecks[1], "phase") == "after" && graphChecks.All(v => v.GetProperty("exact_match").GetBoolean()));
        var investigation = provenance.GetProperty("investigation");
        Need(S(investigation, "case") == "S03" && S(investigation, "status") == "GATE_ASSISTED_STOP_PASS" && S(investigation, "stop_source") == "G03_SUPERVISOR" && S(investigation, "stop_state") == "SUPPORTED_LIMITED" && investigation.GetProperty("fallback").ValueKind == JsonValueKind.Null);
        var evidence = context.GetProperty("evidence").EnumerateArray().ToArray(); var blocks = provenance.GetProperty("admittedRows").EnumerateArray().ToArray();
        Need(evidence.Length == 1 && blocks.Length == 1); var e = evidence[0]; var block = blocks[0]; var row = e.GetProperty("row");
        Need(S(row, "entry_id") == "E-0002" && S(block, "templateId") == "S03_review_reason" && S(e, "templateId") == "S03_review_reason" && S(block, "querySha256") == Query && S(e, "querySha256") == Query);
        Need(S(e, "rowSha256") == Hash(Canonical(row)) && block.GetProperty("rows").GetArrayLength() == 1 && Equal(row, block.GetProperty("rows")[0]));
        Need(S(block, "rowsSha256") == Hash(Canonical(block.GetProperty("rows"))) && S(e, "rowsSha256") == S(block, "rowsSha256"));
        foreach (var p in binding.EnumerateObject()) Need(Equal(p.Value, block.GetProperty("binding").GetProperty(p.Name)));
        string eid = S(e, "evidenceId"); Need(eid == "b1-" + Hash(Encoding.UTF8.GetBytes("[\"" + publication + "\",0,\"" + S(e, "rowSha256") + "\"]")));
        var claims = response.GetProperty("claims").EnumerateArray().ToArray(); var results = layer.GetProperty("claimResults").EnumerateArray().ToArray();
        Need(claims.Length == 2 && results.Length == 2 && claims.Select(v => S(v, "claimId")).Distinct().Count() == 2 && new[] { "reason", "origin" }.ToHashSet().SetEquals(claims.Select(v => S(v, "field"))));
        foreach (var claim in claims)
        {
            Need(S(claim, "kind") == "RECORDED_FIELD" && S(claim, "subject") == "E-0002" && claim.GetProperty("evidenceIds").GetArrayLength() == 1 && claim.GetProperty("evidenceIds")[0].GetString() == eid && Equal(claim.GetProperty("value"), row.GetProperty(S(claim, "field"))));
            Need(results.Count(v => S(v, "claimId") == S(claim, "claimId") && S(v, "status") == "SUPPORTED") == 1);
        }
        string pointer = S(row, "reason_pointer"); Need(pointer == "/Findings/2/Reasons/0");
        var traces = guard.GetProperty("validatedTrace").EnumerateArray().ToArray();
        Need(traces.Length == 1 && S(traces[0], "evidenceId") == eid && S(traces[0], "subject") == "E-0002" && S(traces[0], "recordedSourcePointer") == pointer && S(traces[0], "rowSha256") == S(e, "rowSha256") && S(traces[0], "snapshotId") == SnapshotId && S(traces[0], "snapshotSha256") == Snapshot);
        Need(!string.IsNullOrWhiteSpace(S(row, "reason")) && !string.IsNullOrWhiteSpace(S(row, "origin")));
        return new(runId, S(context, "requestId"), S(context, "contextId"), S(row, "reason"), S(row, "origin"), pointer, Snapshot, publication);
    }
}
