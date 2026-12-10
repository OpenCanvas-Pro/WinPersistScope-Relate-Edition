using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

internal static class DerivedViewContext
{
    internal const string Version = "0.2.1";
    internal static readonly object[] Capabilities = {
        new { id="GRAPH_RECORDED", version=Version, source="ADMITTED_RELATE_ROWS", questions="Recorded fields and connections", parameters="subjectId", resolution="Supervised host templates", limitations="No verdict", qualification="EXPERIMENTAL" },
        new { id="GRAPH_DERIVED", version=Version, source="WPF_GRAPH_CLUSTER_PROJECTION", questions="Structural components", parameters="snapshot/scope", resolution="GraphClusterProjection", limitations="Current scope only", qualification="OFFLINE_TESTED" },
        new { id="VIEW_STATE", version=Version, source="WPF_CURRENT_VIEW", questions="Active grouping and visibility", parameters="snapshot/scope", resolution="WPF capture", limitations="Not persistent graph facts", qualification="OFFLINE_TESTED" },
        new { id="COLLECTION_SOURCE_CATEGORY", version=Version, source="WPF_COLLECTION_SOURCE_PROJECTION", questions="Collection Sources category of one explicit node, independent of display mode", parameters="subjectId/snapshot/scope", resolution="GraphClusterProjection.Source and displayed group lookup", limitations="No inheritance; no assertion of persistent collection membership", qualification="OFFLINE_TESTED" },
        new { id="VISUAL_GROUP_MEMBERSHIP", version=Version, source="WPF_CURRENT_STRUCTURAL_GROUPS", questions="Structural group of one explicit node", parameters="subjectId", resolution="Exact member lookup in displayed groups", limitations="Structural mode only; scoped numbering", qualification="OFFLINE_TESTED" }
    };
    internal static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    internal static bool IsCollectionRequest(string question) => Regex.IsMatch(question,
        @"\b(cole[çc](ão|ões|ao|oes)|collections?|collection sources|fontes de coleta)\b", RegexOptions.IgnoreCase);
    internal static bool IsRequest(string question) => IsCollectionRequest(question) || Regex.IsMatch(question,
        @"(grupos? estrutu(?:ral|rais)|structural group|structural component|componentes? estrutu(?:ral|rais))", RegexOptions.IgnoreCase);

    internal static JsonElement Resolve(string question, string snapshot, string scope, int mode,
        JsonElement[] allNodes, JsonElement[] visible, JsonElement[] edges, ClusterGroup[] groups, bool partial, string? selected, JsonElement? admittedIntent=null)
    {
        var meaning=SemanticIntentAdmission.Evaluate(question,allNodes.Select(n=>n.GetProperty("id").GetString()!));
        if((string)meaning["disposition"]! != "ADMIT")return SemanticIntentAdmission.Refusal(meaning);
        if(admittedIntent.HasValue&&admittedIntent.Value.ValueKind==JsonValueKind.Object&&admittedIntent.Value.TryGetProperty("contractVersion",out var version)&&version.ValueKind==JsonValueKind.String&&version.GetString()!=SemanticIntentAdmission.IntentVersion)return JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="SEMANTIC_CONTRACT_STALE",promote=false});
        if(!admittedIntent.HasValue||!SemanticIntentAdmission.Canonical(admittedIntent.Value).SequenceEqual(SemanticIntentAdmission.Canonical(JsonSerializer.SerializeToElement(meaning))))return JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="SEMANTIC_BINDING_INVALID",promote=false});
        if((string)meaning["productDomain"]! != "APPROVED_DERIVED_VIEW")return JsonSerializer.SerializeToElement(new{state="INSUFFICIENT_FOR_REQUEST",reason="UNSUPPORTED_CAPABILITY",promote=false});
        if (IsCollectionRequest(question)) return ResolveCollection(question,snapshot,scope,mode,allNodes,visible,edges,groups,partial,selected);
        var ids = new[]{(string)meaning["subjectId"]!};
        object Failure(string reason) => new { state="INSUFFICIENT_FOR_REQUEST", reason, capability="VISUAL_GROUP_MEMBERSHIP", provenance="DERIVED_VIEW_STATE", promote=false, sufficiency="UNQUALIFIED_EXPERIMENTAL" };
        if (!Regex.IsMatch(snapshot,@"^[a-fA-F0-9]{64}$")) return JsonSerializer.SerializeToElement(Failure("VIEW_SNAPSHOT_UNAVAILABLE"));
        if (mode!=1) return JsonSerializer.SerializeToElement(Failure("STRUCTURAL_GROUPING_NOT_ACTIVE: enable Structural Groups; no neighbors substitution."));
        if(ids.Length!=1) return JsonSerializer.SerializeToElement(Failure("ONE_EXISTING_NODE_REQUIRED"));
        var group=groups.SingleOrDefault(g=>g.Members.Contains(ids[0],StringComparer.Ordinal));
        if(group is null) return JsonSerializer.SerializeToElement(Failure("NODE_NOT_IN_VISIBLE_GROUP_SCOPE"));
        string scopeHash=Hash(JsonSerializer.Serialize(new {scope,mode,visible=visible.Select(n=>n.GetProperty("id").GetString()).OrderBy(x=>x,StringComparer.Ordinal),edges,groups}));
        var context=new {contractVersion=Version,snapshotSha256=snapshot,viewVersion=scopeHash,groupingMode="STRUCTURAL",scopeIdentity=Hash(scope),
            subjectId=ids[0],groupIdentity=Hash(snapshot+"|"+scopeHash+"|"+group.Key),groupKey=group.Key,groupLabel=group.Name,
            visibleMembers=group.Members.Length,totalMembers=(int?)null,members=group.Members,partial,algorithmVersion=GraphClusterProjection.AlgorithmVersion,
            provenance="DERIVED_VIEW_STATE",structureKind="DERIVED_STRUCTURE",scopeKind="VIEW_STATE",selectionKind="USER_SELECTION",selectedNode=selected};
        bool english=Regex.IsMatch(question,@"\b(which|what|structural)\b",RegexOptions.IgnoreCase)&&!question.Contains("grupo",StringComparison.OrdinalIgnoreCase);
        string text=english?$"{ids[0]} belongs to {group.Name}, with {group.Members.Length} visible nodes in the current scope. This is a derived view group, not a recorded Relate property.":$"{ids[0]} pertence ao {group.Name}, com {group.Members.Length} nós visíveis no escopo atual. É um grupo derivado da visualização, não uma propriedade registrada no Relate.";
        return JsonSerializer.SerializeToElement(new { state="DERIVED_VIEW_ANSWER",semanticIntent=meaning,semanticViewBinding=Hash(SemanticIntentAdmission.QuestionHash(question)+"|"+SemanticIntentAdmission.PolicySha+"|"+JsonSerializer.Serialize(context)),capabilityRegistry=Capabilities,capability="VISUAL_GROUP_MEMBERSHIP",context,text,promote=false,sufficiency="UNQUALIFIED_EXPERIMENTAL",
            limitations=new[]{"CURRENT_VIEW_SCOPE_ONLY","SCOPED_GROUP_NUMBERING","TOTAL_MEMBERS_NOT_ASSERTED","NOT_MALWARE_VERDICT"} });
    }
    static JsonElement ResolveCollection(string question,string snapshot,string scope,int mode,
        JsonElement[] allNodes,JsonElement[] visible,JsonElement[] edges,ClusterGroup[] groups,bool partial,string? selected)
    {
        JsonElement Failure(string state,string reason) => JsonSerializer.SerializeToElement(new {state,reason,capability="COLLECTION_SOURCE_CATEGORY",promote=false,sufficiency="UNQUALIFIED_EXPERIMENTAL"});
        if (Regex.IsMatch(question,@"(cole[çc](ão|ões|ao|oes).*(registrad|persist)|recorded.*collection|stored.*collection|collection.*(recorded|persistent))",RegexOptions.IgnoreCase))
            return Failure("INSUFFICIENT_FOR_REQUEST","UNSUPPORTED_CAPABILITY: pertença persistida a coleção não tem contrato qualificado. Collection Sources é uma categoria derivada, não uma relação de pertença.");

        if(!Regex.IsMatch(snapshot,@"^[a-fA-F0-9]{64}$")) return Failure("INSUFFICIENT_FOR_REQUEST","VIEW_SNAPSHOT_UNAVAILABLE");
        var ids=new[]{(string)SemanticIntentAdmission.Evaluate(question,allNodes.Select(n=>n.GetProperty("id").GetString()!))["subjectId"]!};
        if(ids.Length!=1) return Failure("INSUFFICIENT_FOR_REQUEST","ONE_EXISTING_NODE_REQUIRED");
        var matches=visible.Where(n=>n.GetProperty("id").GetString()==ids[0]).ToArray();
        if(matches.Length!=1) return Failure("INSUFFICIENT_FOR_REQUEST","NODE_NOT_IN_VISIBLE_GROUP_SCOPE");
        var assignment=GraphClusterProjection.Source(matches[0]);
        // Display mode controls painting, not the availability of this deterministic calculation.
        var categoryGroups = mode==2 ? groups : GraphClusterProjection.Build(2,visible,edges,partial);
        var group=categoryGroups.SingleOrDefault(g=>g.Key=="source:"+assignment.Category&&g.Members.Contains(ids[0],StringComparer.Ordinal));
        if(group is null) return Failure("INSUFFICIENT_FOR_REQUEST","COLLECTION_PROJECTION_MISMATCH");
        bool assigned=assignment.Category!="Unattributed Context";
        string scopeHash=Hash(JsonSerializer.Serialize(new {scope,mode,visible,edges,groups=categoryGroups}));
        var context=new {contractVersion=Version,snapshotSha256=snapshot,viewVersion=scopeHash,groupingMode="COLLECTION_SOURCES",displayedGroupingMode=mode,displayedGroupingEnabled=mode==2,resolution="SAME_WPF_PROJECTION_INDEPENDENT_OF_DISPLAY",scopeIdentity=Hash(scope),
            subjectId=ids[0],groupIdentity=Hash(snapshot+"|"+scopeHash+"|"+group.Key),groupKey=group.Key,groupLabel=group.Name,
            categoryStatus=assigned?"EXPLICIT_RECORDED_SOURCE_ASSIGNMENT":"NO_SUPPORTED_SOURCE_ASSIGNMENT",assignmentBasis=assignment.Basis,
            visibleMembers=group.Members.Length,totalMembers=(int?)null,members=group.Members,partial,algorithmVersion=GraphClusterProjection.SourceAlgorithmVersion,
            provenance="DERIVED_VIEW_STATE",structureKind="DERIVED_STRUCTURE",scopeKind="VIEW_STATE",selectionKind="USER_SELECTION",selectedNode=selected,
            persistentCollectionMembership="NOT_ASSERTED",sourceInheritance=false};
        bool english=Regex.IsMatch(question,@"\b(which|what|does|belongs|collection)\b",RegexOptions.IgnoreCase)&&!Regex.IsMatch(question,@"cole[çc]",RegexOptions.IgnoreCase);
        string text=english
            ? assigned?$"By the Collection Sources rule, {ids[0]} is classified as {group.Name}, based on its own recorded source fields. This does not establish persistent collection membership.":$"By the Collection Sources rule, {ids[0]} is Unattributed Context: no supported source assignment is recorded on this node. A neighbor's category is not inherited; persistent collection membership is not determined."
            : assigned?$"Pela regra de Collection Sources, {ids[0]} está na categoria {group.Name}, baseada nos campos de origem do próprio nó. Isso não comprova pertença persistida a uma coleção.":$"Pela regra de Collection Sources, {ids[0]} está em Unattributed Context: o próprio nó não possui atribuição de origem suportada pela regra. Não herda a categoria de seus vizinhos; a pertença persistida a uma coleção não foi determinada.";
        return JsonSerializer.SerializeToElement(new {state="DERIVED_VIEW_ANSWER",semanticIntent=SemanticIntentAdmission.Evaluate(question,allNodes.Select(n=>n.GetProperty("id").GetString()!)),semanticViewBinding=Hash(SemanticIntentAdmission.QuestionHash(question)+"|"+SemanticIntentAdmission.PolicySha+"|"+JsonSerializer.Serialize(context)),capabilityRegistry=Capabilities,capability="COLLECTION_SOURCE_CATEGORY",context,text,
            promote=false,sufficiency="UNQUALIFIED_EXPERIMENTAL",limitations=new[]{"CURRENT_VIEW_SCOPE_ONLY","NO_SOURCE_INHERITANCE","PERSISTENT_MEMBERSHIP_NOT_ASSERTED","NOT_MALWARE_VERDICT"}});
    }
    internal static bool Same(JsonElement a,JsonElement b) => a.GetRawText()==b.GetRawText();
}
