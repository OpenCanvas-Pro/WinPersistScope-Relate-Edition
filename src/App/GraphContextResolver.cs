using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;
internal sealed record PriorityContextItem(string Id,bool Review,bool Conflict);
internal sealed record GraphContextCapture(JsonElement Snapshot,JsonElement Graph,string ViewIdentity,string[] VisibleIds,PriorityContextItem[] Priorities);
internal static class GraphContextResolver
{
    internal const string Version="wps.smith.graph-context/1.0.0";
    internal static bool IsFamily(string? family)=>family is "GRAPH_NODE_COUNT" or "GRAPH_RELATIONSHIP_COUNT" or "GRAPH_OVERVIEW" or "GRAPH_PRIORITIES";
    internal static JsonElement Failure(string reason)=>JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason,promote=false});
    internal static JsonElement Resolve(string question,GraphContextCapture capture,JsonElement admittedIntent)
    {
        try
        {
            var snapshot=capture.Snapshot;string hash=snapshot.GetProperty("snapshot_sha256").GetString()!;
            if(!Regex.IsMatch(hash,"\\A[a-f0-9]{64}\\z")||snapshot.GetProperty("revision").GetInt64()<0||string.IsNullOrWhiteSpace(snapshot.GetProperty("corpus_id").GetString())||string.IsNullOrWhiteSpace(snapshot.GetProperty("snapshot_id").GetString())||capture.Graph.GetProperty("snapshotSha256").GetString()!=hash)return Failure("GRAPH_CONTEXT_UNAVAILABLE");
            var nodes=capture.Graph.GetProperty("nodes").EnumerateArray().ToArray();var edges=capture.Graph.GetProperty("edges").EnumerateArray().ToArray();var ids=nodes.Select(n=>n.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
            if(ids.Count!=nodes.Length||ids.Any(string.IsNullOrWhiteSpace)||edges.Any(e=>!ids.Contains(e.GetProperty("source").GetString()!)||!ids.Contains(e.GetProperty("target").GetString()!)||string.IsNullOrWhiteSpace(e.GetProperty("type").GetString())))return Failure("GRAPH_CONTEXT_UNAVAILABLE");
            var meaning=SemanticIntentAdmission.Evaluate(question,ids);
            if((string)meaning["disposition"]! != "ADMIT")return SemanticIntentAdmission.Refusal(meaning);
            if(!SemanticIntentAdmission.Canonical(admittedIntent).SequenceEqual(SemanticIntentAdmission.Canonical(JsonSerializer.SerializeToElement(meaning))))return Failure("SEMANTIC_BINDING_INVALID");
            string family=(string)meaning["requestedAnswerFamily"]!;
            if((string)meaning["productDomain"]! != "APPROVED_DERIVED_VIEW"||!IsFamily(family))return Failure("UNSUPPORTED_CAPABILITY");
            string scope=family=="GRAPH_PRIORITIES"?"CURRENT_VIEW_CONTEXT":"FULL_SNAPSHOT_CONTEXT";
            string source=family=="GRAPH_PRIORITIES"?"CURRENT_VISIBLE_INVESTIGATION_PRIORITIES":"ADMITTED_GRAPH_SNAPSHOT";
            var metrics=new List<object>();string text;
            switch(family)
            {
                case "GRAPH_NODE_COUNT":text=$"The current admitted graph contains {nodes.Length} nodes.";metrics.Add(new{label="Nodes",value=nodes.Length});break;
                case "GRAPH_RELATIONSHIP_COUNT":text=$"The current admitted graph contains {edges.Length} stored directed relationships. This counts relationship records, not unique connected node pairs.";metrics.Add(new{label="Stored relationships",value=edges.Length});break;
                case "GRAPH_OVERVIEW":text=$"The current admitted graph contains {nodes.Length} nodes and {edges.Length} stored directed relationships.";metrics.Add(new{label="Nodes",value=nodes.Length});metrics.Add(new{label="Stored relationships",value=edges.Length});break;
                default:
                    if(string.IsNullOrWhiteSpace(capture.ViewIdentity)||capture.VisibleIds.Distinct(StringComparer.Ordinal).Count()!=capture.VisibleIds.Length||capture.VisibleIds.Any(id=>!ids.Contains(id))||capture.Priorities.Select(p=>p.Id).Distinct(StringComparer.Ordinal).Count()!=capture.Priorities.Length||capture.Priorities.Any(p=>!capture.VisibleIds.Contains(p.Id,StringComparer.Ordinal)||!(p.Review||p.Conflict)))return Failure("GRAPH_CONTEXT_UNAVAILABLE");
                    int conflicts=capture.Priorities.Count(p=>p.Conflict),reviews=capture.Priorities.Count(p=>p.Review),both=capture.Priorities.Count(p=>p.Review&&p.Conflict);
                    text=$"There {(capture.Priorities.Length==1?"is":"are")} {capture.Priorities.Length} visible observation{(capture.Priorities.Length==1?"":"s")} requiring attention in the current graph view: {conflicts} conflicting observation{(conflicts==1?"":"s")} and {reviews} recorded review priorit{(reviews==1?"y":"ies")}.";
                    if(both>0)text+=$" {both} observation{(both==1?" appears":"s appear")} in both categories; the total counts each observation once.";
                    text+=" These observations are not malware verdicts. Presentation is ordered by node ID, not threat severity.";
                    metrics.Add(new{label="Visible observations requiring attention",value=capture.Priorities.Length});metrics.Add(new{label="Conflicting observations",value=conflicts});metrics.Add(new{label="Recorded review priorities",value=reviews});break;
            }
            string captureHash=DerivedViewContext.Hash(JsonSerializer.Serialize(new{snapshot,capture.Graph,view=family=="GRAPH_PRIORITIES"?capture.ViewIdentity:null,visible=family=="GRAPH_PRIORITIES"?capture.VisibleIds:null,priorities=family=="GRAPH_PRIORITIES"?capture.Priorities:null}));
            var context=new{contractVersion=Version,snapshotSha256=hash,corpusId=snapshot.GetProperty("corpus_id").GetString(),snapshotId=snapshot.GetProperty("snapshot_id").GetString(),revision=snapshot.GetProperty("revision").GetInt64(),scopeKind=scope,provenance=source,contextIdentity=captureHash,viewIdentity=family=="GRAPH_PRIORITIES"?capture.ViewIdentity:null,backendRetrieval="NOT_PERFORMED",backendAuthorizationConsumption=0,answerEvidence="NOT_ASSERTED"};
            return JsonSerializer.SerializeToElement(new{state="DERIVED_VIEW_ANSWER",capability=family,semanticIntent=meaning,context,text,contextMetrics=metrics,semanticViewBinding=DerivedViewContext.Hash(SemanticIntentAdmission.QuestionHash(question)+"|"+SemanticIntentAdmission.PolicySha+"|"+captureHash+"|"+Version),promote=false,sufficiency="LOCAL_CONTEXT_ONLY",limitations=new[]{family=="GRAPH_PRIORITIES"?"CURRENT_VISIBLE_SCOPE_ONLY":"ADMITTED_SNAPSHOT_ONLY","NOT_INDEPENDENT_BACKEND_RETRIEVAL","NOT_MALWARE_VERDICT"}});
        }
        catch(Exception e) when(e is KeyNotFoundException or InvalidOperationException or ArgumentException or JsonException){return Failure("GRAPH_CONTEXT_UNAVAILABLE");}
    }
}
