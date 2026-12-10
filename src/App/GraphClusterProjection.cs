using System.Text.Json;
namespace RelatePreview;

internal sealed record ClusterGroup(string Key,string Name,string Type,string[] Members,bool Partial,IReadOnlyDictionary<string,string> Basis);
internal static class GraphClusterProjection
{
    internal const string SourceAlgorithmVersion = "GraphClusterProjection.Source/1";
    internal const string AlgorithmVersion = "GraphClusterProjection.Components/1";
    internal static string[][] Components(IEnumerable<string> ids,JsonElement[] edges)
    {
        var adjacent=ids.Distinct(StringComparer.Ordinal).ToDictionary(id=>id,_=>new SortedSet<string>(StringComparer.Ordinal),StringComparer.Ordinal);
        foreach(var edge in edges)
        {
            string a=edge.GetProperty("source").GetString()!,b=edge.GetProperty("target").GetString()!;
            if(adjacent.ContainsKey(a)&&adjacent.ContainsKey(b)){adjacent[a].Add(b);adjacent[b].Add(a);}
        }
        var unseen=new SortedSet<string>(adjacent.Keys,StringComparer.Ordinal);var result=new List<string[]>();
        while(unseen.Count>0)
        {
            string root=unseen.Min!;unseen.Remove(root);var members=new SortedSet<string>(StringComparer.Ordinal){root};var queue=new Queue<string>();queue.Enqueue(root);
            while(queue.TryDequeue(out var id))foreach(string next in adjacent[id])if(unseen.Remove(next)){members.Add(next);queue.Enqueue(next);}
            result.Add(members.ToArray());
        }
        return result.ToArray();
    }
    internal static (string Category,string Basis) Source(JsonElement node)
    {
        var labels=node.GetProperty("labels").EnumerateArray().Select(x=>x.GetString()).ToHashSet(StringComparer.Ordinal);
        var props=node.GetProperty("props");
        string? String(string key)=>props.TryGetProperty(key,out var value)&&value.ValueKind==JsonValueKind.String?value.GetString():null;
        // Exact fields of the LAB-002 admitted projection, not substrings, connectivity or spatial proximity.
        if(labels.Contains("PersistenceEntry")||labels.Contains("Source"))
        {
            string? recorded=String("source_type");
            string? category=recorded switch {"UserStartup" or "CommonStartup"=>"Startup Folders","RegistryRun" or "RegistryRunOnce"=>"Registry Run / RunOnce",_=>null};
            if(category is not null)return(category,"props.source_type="+recorded+"; LAB-002 Findings.SourceType projection"+(String("source_pointer") is string pointer?"; source_pointer="+pointer:""));
        }
        if(labels.Contains("ScheduledTaskDefinition")&&String("collection_state")=="DefinitionCollected"
            &&String("evaluation_status")=="InventoryOnlyNotHeuristicallyAssessed")
            return("Scheduled Tasks","labels=ScheduledTaskDefinition; props.collection_state=DefinitionCollected; props.evaluation_status=InventoryOnlyNotHeuristicallyAssessed; LAB-002 ScheduledTasks projection"+(String("source_pointer") is string p?"; source_pointer="+p:""));
        return("Unattributed Context","No supported recorded collection-source assignment on this node; no inheritance through relationships.");
    }
    internal static ClusterGroup[] Build(int mode,JsonElement[] visible,JsonElement[] edges,bool partial)
    {
        if(mode==0)return Array.Empty<ClusterGroup>();
        if(mode==1)return Components(visible.Select(n=>n.GetProperty("id").GetString()!),edges)
            .Select((ids,i)=>new ClusterGroup("structural:"+ids[0],"Structural Group "+(i+1),"Visible structural component",ids,partial,new Dictionary<string,string>())).ToArray();
        return visible.Select(n=>(Id:n.GetProperty("id").GetString()!,Assignment:Source(n)))
            .GroupBy(x=>x.Assignment.Category,StringComparer.Ordinal).OrderBy(g=>g.Key,StringComparer.Ordinal)
            .Select(g=>new ClusterGroup("source:"+g.Key,g.Key,g.Key=="Unattributed Context"?"Unattributed context":"Recorded collection source",g.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray(),partial,
                g.ToDictionary(x=>x.Id,x=>x.Assignment.Basis,StringComparer.Ordinal))).ToArray();
    }
}
