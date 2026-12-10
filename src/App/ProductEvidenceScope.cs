using System.Text.Json;
namespace RelatePreview;

// Pure scene binding. Never infer graph evidence from prose, IDs alone, or model visual hints.
internal sealed record ProductEvidenceScope(string Snapshot, HashSet<string> Nodes, HashSet<string> RelationshipKeys)
{
    internal static ProductEvidenceScope From(JsonElement result, JsonElement graph)
    {
        string snapshot = graph.GetProperty("snapshotSha256").GetString()!;
        if (result.GetProperty("state").GetString() != "EXPERIMENTAL_SUPPORTED_TYPED" || result.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString() != snapshot)
            throw new InvalidOperationException("Evidence does not match the active snapshot.");
        var facts = result.GetProperty("answer").EnumerateArray().ToArray();
        if (facts.Length is < 1 or > 32) throw new InvalidOperationException("Invalid evidence count.");
        var ids = new HashSet<string>(StringComparer.Ordinal); var keys = new HashSet<string>(StringComparer.Ordinal); var factIds = new HashSet<string>(StringComparer.Ordinal);
        var nodes = graph.GetProperty("nodes").EnumerateArray().ToDictionary(n => n.GetProperty("id").GetString()!, StringComparer.Ordinal);
        var edges = graph.GetProperty("edges").EnumerateArray().ToArray();
        foreach (var fact in facts)
        {
            if (!factIds.Add(fact.GetProperty("factId").GetString()!)) throw new InvalidOperationException("Duplicate fact.");
            string subject = fact.GetProperty("subjectId").GetString()!;
            if (!nodes.TryGetValue(subject, out var node)) throw new InvalidOperationException("Evidence node is absent.");
            var value = fact.GetProperty("value");
            if (fact.GetProperty("kind").GetString() == "RELATIONSHIP")
            {
                var occurrences = new Dictionary<string, int>(StringComparer.Ordinal); string? admitted = null;
                foreach (var edge in edges)
                {
                    string raw = edge.GetRawText(); occurrences.TryGetValue(raw, out int occurrence); occurrences[raw] = occurrence + 1;
                    string key = snapshot + "|" + raw + "|" + occurrence;
                    if (!keys.Contains(key) && JsonElement.DeepEquals(edge, value)) { admitted = key; break; }
                }
                string source = value.GetProperty("source").GetString()!, target = value.GetProperty("target").GetString()!;
                if (admitted is null || (subject != source && subject != target) || !nodes.ContainsKey(source) || !nodes.ContainsKey(target)) throw new InvalidOperationException("Relationship evidence is absent or altered.");
                keys.Add(admitted); ids.Add(source); ids.Add(target);
            }
            else if (fact.GetProperty("kind").GetString() == "PROPERTY")
            {
                string field = fact.GetProperty("field").GetString()!;
                if (!node.GetProperty("props").TryGetProperty(field, out var recorded) || !JsonElement.DeepEquals(recorded, value)) throw new InvalidOperationException("Property evidence is absent or altered.");
            }
            else throw new InvalidOperationException("Unsupported evidence kind.");
            ids.Add(subject);
        }
        return new(snapshot, ids, keys);
    }
}
