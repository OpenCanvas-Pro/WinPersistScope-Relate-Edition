using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

// Only the UI-approved projection is exported; no file/receipt discovery occurs here.
public sealed record EvidenceMetric(string Label,string Value);
public static class ResponseArtifacts
{
    static readonly HashSet<string> Secrets=new(StringComparer.OrdinalIgnoreCase){"consentToken","scopeToken","authorizationToken","delegationKey","WPS_DELEGATION_KEY"};
    public static string DiagnosticJson(object value)
    {
        using var doc=JsonDocument.Parse(JsonSerializer.Serialize(value));
        object? Project(JsonElement e)=>e.ValueKind switch {
            JsonValueKind.Object=>e.EnumerateObject().Where(p=>!Secrets.Contains(p.Name)).ToDictionary(p=>p.Name,p=>Project(p.Value)),
            JsonValueKind.Array=>e.EnumerateArray().Select(Project).ToArray(),
            _=>e.Clone()};
        return JsonSerializer.Serialize(Project(doc.RootElement),new JsonSerializerOptions{WriteIndented=true});
    }
    public static string Filename(string? identity,DateTimeOffset now)=>"WPS_SMITH_Execution_"+(identity is not null&&Regex.IsMatch(identity,"\\A[a-f0-9]{32}\\z")?identity[..12]:now.UtcDateTime.ToString("yyyyMMdd_HHmmss_fff"))+".json";
    public static string Save(string json,Func<string?> choose,Action<string,byte[]> write)
    {
        string? path=choose();if(path is null)return "CANCELLED";
        try{using var parsed=JsonDocument.Parse(json);write(path,new UTF8Encoding(false,true).GetBytes(json));return "SAVED";}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException or JsonException or EncoderFallbackException){return "WRITE_FAILED";}
    }
    public static EvidenceMetric[] Metrics(JsonElement result,int narrative)
    {
        string claims="Not observed",answer="Not observed";
        if(result.TryGetProperty("groundedness",out var g)&&g.TryGetProperty("supported",out var s)&&g.TryGetProperty("assessed",out var a))claims=$"{s}/{a}";
        int? admitted=null;
        if(result.TryGetProperty("executionDiagnostics",out var d)&&d.ValueKind==JsonValueKind.Object&&d.TryGetProperty("admittedFactCount",out var n)&&n.TryGetInt32(out int count)&&count>=0)admitted=count;
        int? returned=result.TryGetProperty("answer",out var f)&&f.ValueKind==JsonValueKind.Array?f.GetArrayLength():null;
        if(admitted.HasValue&&returned.HasValue)answer=$"{returned}/{admitted}";
        string shown=returned.HasValue?$"{narrative}/{returned}":"Not observed";
        return new[]{new EvidenceMetric("Claims validated",claims),new EvidenceMetric("Answer coverage",answer),new EvidenceMetric("Narrative coverage",shown)};
    }
    public static string Coverage(JsonElement result,int narrative)=>string.Join("  ·  ",Metrics(result,narrative).Select(m=>m.Label+": "+m.Value));
}
