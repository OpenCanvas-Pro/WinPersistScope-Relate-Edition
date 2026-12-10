using System.Text.Json;
namespace RelatePreview;

public sealed record EvidenceVisibility(string State,int VisibleNodes,int TotalNodes,int VisibleRelationships,int TotalRelationships,string Message)
{
    public bool HighlightEnabled=>State is "ALL_VISIBLE" or "PARTIALLY_VISIBLE";
    public bool FocusEnabled=>State is "ALL_VISIBLE" or "PARTIALLY_VISIBLE" or "HIDDEN";
    public static EvidenceVisibility Unavailable()=>new("UNAVAILABLE",0,0,0,0,"Evidence is unavailable under the current snapshot or integrity restrictions. This is not a hidden-view result.");
    public static EvidenceVisibility Evaluate(JsonElement result,JsonElement graph,IEnumerable<string> nodes,IEnumerable<string> relationships)
    {
        try
        {
            if(result.GetProperty("state").GetString()!="EXPERIMENTAL_SUPPORTED_TYPED"||result.GetProperty("answer").GetArrayLength()==0)return new("NONE",0,0,0,0,"No admitted visual evidence is associated with this answer.");
            var admitted=ProductEvidenceScope.From(result,graph);int n=admitted.Nodes.Intersect(nodes,StringComparer.Ordinal).Count(),e=admitted.RelationshipKeys.Intersect(relationships,StringComparer.Ordinal).Count();
            string state=n==admitted.Nodes.Count&&e==admitted.RelationshipKeys.Count?"ALL_VISIBLE":n==0&&e==0?"HIDDEN":"PARTIALLY_VISIBLE";
            string message=state switch{"HIDDEN"=>"Evidence outside the current view. Use Focus to reveal it without losing your previous exploration.","PARTIALLY_VISIBLE"=>"Some answer evidence is outside the current view. Highlight and Center operate on the visible intersection; use Focus to reveal the admitted evidence scope.",_=>"All admitted answer evidence is visible in the current view."};
            return new(state,n,admitted.Nodes.Count,e,admitted.RelationshipKeys.Count,message);
        }
        catch(Exception ex) when(ex is InvalidOperationException or KeyNotFoundException or JsonException){return Unavailable();}
    }
}
