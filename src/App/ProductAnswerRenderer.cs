using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

internal sealed record SmithMetric(string Label,int Value);
internal sealed record SmithPresentation(string Text,SmithMetric[] Metrics,int SummarizedFacts,string Origin);
internal static class ProductAnswerRenderer
{
    internal static string Label(string value)=>Regex.Replace(Regex.Replace(value,"(?<=[a-z])(?=[A-Z])"," "),"[_-]+"," ");
    static string Key(string value)=>Regex.Replace(value,"[_ -]","").ToLowerInvariant();
    static string Value(JsonElement value)=>value.ValueKind switch {JsonValueKind.String=>"“"+value.GetString()+"”",JsonValueKind.True=>"true",JsonValueKind.False=>"false",JsonValueKind.Null=>"null",JsonValueKind.Object=>"a structured value (see supporting evidence)",JsonValueKind.Array=>$"an array with {value.GetArrayLength()} entries (see supporting evidence)",_=>value.GetRawText()};
    static string Clause(JsonElement fact)
    {
        string field=fact.GetProperty("field").GetString()!,value=Value(fact.GetProperty("value"));
        return Key(field) switch {
            "taskstate"=>"its recorded state is "+value,
            "triggercount"=>"the recorded trigger count is "+value,
            "taskpath"=>"the recorded task path is "+value,
            "collectionstate"=>fact.GetProperty("value").ValueKind==JsonValueKind.String&&fact.GetProperty("value").GetString()=="DefinitionCollected"?"its recorded definition was collected":"the collection state is "+value,
            "evaluationstatus"=>fact.GetProperty("value").ValueKind==JsonValueKind.String&&fact.GetProperty("value").GetString()=="InventoryOnlyNotHeuristicallyAssessed"?"the record indicates inventory only, without heuristic assessment":"the assessment status is "+value,
            "reviewlevel"=>"the recorded review level is "+value,
            "targetcheck"=>"the recorded target check is "+value,
            "targetexistsstatus"=>"the recorded target-existence status is "+value,
            "sourcepointer"=>"the recorded source pointer is "+value,
            _=>Label(field)+" is "+value};
    }
    static bool Technical(JsonElement f)=>Regex.IsMatch(f.GetProperty("field").GetString()!,"hash|digest|sha[0-9]*|manifest",RegexOptions.IgnoreCase)||f.GetProperty("value").ValueKind==JsonValueKind.String&&Regex.IsMatch(f.GetProperty("value").GetString()!,"^[a-fA-F0-9]{48,}$");
    internal static string Plan(JsonElement plan)
    {
        string id=plan.GetProperty("subjectId").GetString()!;
        return plan.GetProperty("operation").GetString() switch {
            "ENTITY_PROPERTIES"=>$"I identified {id} and prepared a bounded read-only investigation of its recorded attributes.",
            "RECORDED_PROVENANCE"=>$"I can retrieve the source pointer recorded for {id}. This does not independently resolve the document.",
            "NEIGHBORS"=>$"I identified {id} and prepared a bounded read-only investigation of its {Direction(plan.GetProperty("direction").GetString())} connections.",
            _=>"A bounded read-only plan is ready for review."};
    }
    static string Direction(string? value)=>value switch {"OUT"=>"outgoing","IN"=>"incoming",_=>"incoming and outgoing"};
    internal static SmithPresentation Present(JsonElement result)
    {
        if(result.GetProperty("state").GetString()!="EXPERIMENTAL_SUPPORTED_TYPED")throw new InvalidOperationException("No validated answer.");
        var facts=result.GetProperty("answer").EnumerateArray().ToArray();if(facts.Length==0)throw new InvalidOperationException("No validated claims.");
        var paragraphs=new List<string>();var metrics=new List<SmithMetric>();int shown=0;
        string? operation=result.TryGetProperty("plan",out var plan)&&plan.TryGetProperty("operation",out var op)?op.GetString():null;
        foreach(var group in facts.GroupBy(f=>f.GetProperty("subjectId").GetString()))
        {
            var properties=group.Where(f=>f.GetProperty("kind").GetString()=="PROPERTY").ToArray();
            if(properties.Length>0)
            {
                if(operation=="RECORDED_PROVENANCE"&&properties.All(f=>Key(f.GetProperty("field").GetString()!)=="sourcepointer"))
                {paragraphs.Add($"The recorded source pointer for {group.Key} is {Value(properties[0].GetProperty("value"))}. Independent document resolution is not established by this answer.");shown++;}
                else
                {
                    var display=properties.Where(f=>f.GetProperty("value").ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)&&!Technical(f)&&!(Key(f.GetProperty("field").GetString()!)=="id"&&f.GetProperty("value").ToString()==group.Key)).ToArray();
                    var taskName=display.FirstOrDefault(f=>Key(f.GetProperty("field").GetString()!)=="taskname"&&f.GetProperty("value").ValueKind==JsonValueKind.String&&!string.IsNullOrWhiteSpace(f.GetProperty("value").GetString()));
                    var name=display.FirstOrDefault(f=>Key(f.GetProperty("field").GetString()!)=="name"&&f.GetProperty("value").ValueKind==JsonValueKind.String&&!string.IsNullOrWhiteSpace(f.GetProperty("value").GetString()));
                    var opening=taskName.ValueKind==JsonValueKind.Object?taskName:name;
                    var used=new HashSet<string>(StringComparer.Ordinal);var suppressed=new HashSet<string>(StringComparer.Ordinal);
                    if(opening.ValueKind==JsonValueKind.Object)
                    {
                        paragraphs.Add($"I found {(taskName.ValueKind==JsonValueKind.Object?"the recorded task ":"")}{opening.GetProperty("value").GetString()} ({group.Key}) in the admitted evidence.");used.Add(opening.GetProperty("factId").GetString()!);
                        // Same value does not establish two meanings. The omitted redundant name is NOT counted.
                        if(taskName.ValueKind==JsonValueKind.Object&&name.ValueKind==JsonValueKind.Object&&taskName.GetProperty("value").GetString()==name.GetProperty("value").GetString())suppressed.Add(name.GetProperty("factId").GetString()!);
                    }
                    else paragraphs.Add($"I found recorded attributes for {group.Key} in the admitted evidence.");
                    var categories=new[]{("Identity",new[]{"id","name","artifactkind","kind","type"}),("Source and location",new[]{"sourcetype","sourcekind","taskpath","taskname","path","location"}),("Recorded task details",new[]{"taskstate","triggercount","collectionstate","evaluationstatus"}),("Recorded review",new[]{"reviewlevel","reasoncount","reasonscount","reasons"}),("Recorded target check",new[]{"targetcheck","targetexistsstatus","targetexistsattempted","targetcheckattempted","targetexists"}),("Evidence reference",new[]{"sourcepointer"})};
                    foreach(var (title,keys) in categories)
                    {
                        var selected=display.Where(f=>!used.Contains(f.GetProperty("factId").GetString()!)&&!suppressed.Contains(f.GetProperty("factId").GetString()!)&&keys.Contains(Key(f.GetProperty("field").GetString()!))).ToArray();
                        if(selected.Length==0)continue;
                        paragraphs.Add(title+": "+string.Join("; ",selected.Select(Clause))+".");
                        foreach(var f in selected)used.Add(f.GetProperty("factId").GetString()!);
                    }
                    var other=display.Where(f=>!used.Contains(f.GetProperty("factId").GetString()!)&&!suppressed.Contains(f.GetProperty("factId").GetString()!)).ToArray();
                    if(other.Length>0)paragraphs.Add("Other recorded details: "+string.Join("; ",other.Select(Clause))+".");
                    shown+=used.Count+other.Length;
                    if(used.Count+other.Length<properties.Length)paragraphs.Add("All original facts, including identifiers, redundant labels and structured values, remain available in Supporting evidence.");
                }
            }
            var links=group.Where(f=>f.GetProperty("kind").GetString()=="RELATIONSHIP").Select(f=>f.GetProperty("value")).ToArray();
            if(links.Length>0)
            {
                var neighbors=links.SelectMany(e=>new[]{e.GetProperty("source").GetString()!,e.GetProperty("target").GetString()!}).Where(id=>id!=group.Key).Distinct(StringComparer.Ordinal).Count();
                int outgoing=links.Count(e=>e.GetProperty("source").GetString()==group.Key&&e.GetProperty("target").GetString()!=group.Key);
                int incoming=links.Count(e=>e.GetProperty("target").GetString()==group.Key&&e.GetProperty("source").GetString()!=group.Key);int loops=links.Length-outgoing-incoming;
                paragraphs.Add($"Within the retrieved evidence, {group.Key} has {neighbors} unique directly connected neighbor{(neighbors==1?"":"s")}, represented by {links.Length} validated relationship{(links.Length==1?"":"s")}.");
                paragraphs.Add(outgoing==links.Length?$"All {links.Length} retrieved relationships are outgoing.":incoming==links.Length?$"All {links.Length} retrieved relationships are incoming.":$"Relative to {group.Key}: {outgoing} outgoing, {incoming} incoming and {loops} self-loop relationships.");
                foreach(var type in links.GroupBy(e=>e.GetProperty("type").GetString()!).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).Take(4))metrics.Add(new(type.Key+" relationships",type.Count()));
                if(links.Select(e=>e.GetProperty("type").GetString()).Distinct().Count()>4)paragraphs.Add("The metric cards show the four most frequent recorded relationship types; all types remain available in Supporting evidence.");
                shown+=links.Length;
            }
        }
        if(result.TryGetProperty("limitations",out var limitations)&&limitations.ValueKind==JsonValueKind.Array)
            paragraphs.Add(string.Join(" ",limitations.EnumerateArray().Select(Limitation)));
        paragraphs.Add("Recorded evidence only. These observations do not establish execution, maliciousness or global absence.");
        return new(string.Join("\n\n",paragraphs),metrics.ToArray(),shown,"DETERMINISTIC_PRESENTATION_OF_VALIDATED_CLAIMS");
    }
    static string Limitation(JsonElement value)
    {
        string code=value.ValueKind==JsonValueKind.String?value.GetString()!:value.GetRawText();
        return code switch {
            "SYNTHETIC_ONLY"=>"This investigation uses a synthetic dataset.",
            "ROW_LIMIT_32"=>"The investigation returns at most 32 facts.",
            "HOP_LIMIT_1"=>"Connections are limited to one hop.",
            "NOT_MALWARE_VERDICT"=>"This is not a malware verdict.",
            "RECORDED_DATA_NOT_INDEPENDENT_TRUTH"=>"The recorded data is not independently verified truth.",
            _=>"An additional recorded limitation is “"+code+"”; see Execution details."};
    }
    internal static string Answer(JsonElement result)=>Present(result).Text;
    internal static SmithPresentation Decision(JsonElement result)
    {
        string state=result.GetProperty("state").GetString()!;string code=result.TryGetProperty("reason",out var reason)?reason.GetString()??"":"";
        if(code=="READ_ONLY_QUESTIONS_ONLY"&&result.TryGetProperty("semanticIntent",out var meaning)&&meaning.TryGetProperty("operationIntent",out var intent))
            return new(intent.GetString() switch {"EXECUTION"=>"I can examine recorded actions, but I can't run them. I'm here to help you investigate the evidence.","COMPOUND"=>"Part of your request requires an operation outside my read-only permissions. I can't carry it out.",_=>"I can investigate recorded evidence, but I can't modify or delete it. My access is read-only."},Array.Empty<SmithMetric>(),0,"DETERMINISTIC_SEMANTIC_DECISION");
        string? semanticMessage=code switch {
            "UNSUPPORTED_ANSWER_KIND"=>"The current contracts do not support qualified threat or malware classification. No alternative investigation was executed.",
            "GRAPH_SCOPE_AMBIGUOUS"=>"Do you mean the full admitted graph or the current visible view?",
            "GRAPH_CONTEXT_UNAVAILABLE"=>"The required admitted graph context is unavailable or could not be verified. No backend investigation was started.",
            "VIEW_CONTEXT_STALE"=>"The graph or view changed before this context answer could be published. Please ask again in the current view.",
            "OUT_OF_DOMAIN"=>"That's outside my investigation scope. I'm here to help you explore recorded Windows persistence evidence.",
            "UNSUPPORTED_CONCEPTUAL_CYBERSECURITY"=>"That's a general cybersecurity question. I currently specialize in investigating recorded evidence rather than providing general cybersecurity explanations.",
            "ENTITY_REFERENCE_ABSENT"=>"Which entity would you like me to investigate? Please provide its recorded ID.",
            "ENTITY_REFERENCE_NONEXISTENT"=>"I couldn't find that entity ID in the admitted dataset. Please check the ID and try a new request.",
            "SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX"=>"I could not resolve that reference within the admitted dataset. Please provide one explicit existing entity ID.",
            "ENTITY_REFERENCE_AMBIGUOUS"=>"Which one of the referenced entities should I investigate?",
            "INVESTIGATION_SCOPE_AMBIGUOUS"=>"Please specify the recorded evidence scope you want to investigate.",
            "ORIGINAL_INTENT_UNRESOLVED"=>"Please specify the recorded evidence investigation you want. No operation was executed.",
            "INTENT_OPERATION_MISMATCH"=>"The proposed operation does not preserve your original request. No alternative operation was executed.",
            "SEMANTIC_CONTRACT_STALE"=>"This plan uses an unavailable or outdated semantic contract. Prepare a new plan after the contract is validated.",
            "SEMANTIC_BINDING_INVALID"=>"The original request, semantic decision and plan could not be verified together. No execution was authorized.",
            "SEMANTIC_EVALUATION_UNAVAILABLE"=>"Semantic admission could not be evaluated. No operation was executed.",
            "UNSUPPORTED_CAPABILITY"=>"This investigation family is not supported by the current contracts. No alternative investigation was executed.",
            "UNSUPPORTED_MULTI_SUBJECT_REQUEST" or "UNSUPPORTED_MULTI_SUBJECT_COMPARISON"=>"This request requires multiple subjects. The current contract supports one subject. No partial investigation was executed.",
            _=>null};
        if(semanticMessage is not null)return new(semanticMessage,Array.Empty<SmithMetric>(),0,"DETERMINISTIC_SEMANTIC_DECISION");
        if(code=="SESSION_BLOCKED_RESERVATION_UNCERTAIN")return new("Execution reservation could not be verified. New investigations are blocked. Ask the maintainer to review the local authorization audit before explicitly recovering the product session. No automatic retry or refund was performed.",Array.Empty<SmithMetric>(),0,"DETERMINISTIC_SESSION_BLOCKED");
        if(code.StartsWith("SESSION_BLOCKED",StringComparison.Ordinal))return new("Safe termination could not be fully confirmed. New investigations are blocked. Ask the maintainer to review the lifecycle and external-completion diagnostics before explicitly recovering the product session. Restarting the UI does not prove recovery.",Array.Empty<SmithMetric>(),0,"DETERMINISTIC_SESSION_BLOCKED");
        if(state=="CANCELLED"&&result.TryGetProperty("terminationConfirmed",out var terminated)&&terminated.ValueKind==JsonValueKind.True)return new("Investigation cancelled\n\nYou cancelled this investigation. No answer was promoted.\n\nReady for a new question.",Array.Empty<SmithMetric>(),0,"DETERMINISTIC_CONFIRMED_CANCELLATION");
        if(IsConfirmedZero(result,code))
            return new($"No {Direction(result.GetProperty("queriedDirection").GetString())} relationships for {result.GetProperty("queriedSubject").GetString()} were returned within the approved one-hop investigation scope.\n\nThis bounded result does not establish global absence.",new[]{new SmithMetric("Relationships returned",0)},0,"DETERMINISTIC_ZERO_RESULT_PRESENTATION");
        if(state=="CLARIFY")return new(code.StartsWith("DIRECTION_",StringComparison.Ordinal)?"Would you like to investigate incoming connections, outgoing connections, or both?":"Which node would you like me to investigate? Please provide one existing node ID and, if needed, the connection direction. The available diagnostic does not distinguish an absent ID from an unresolved reference.",Array.Empty<SmithMetric>(),0,"DETERMINISTIC_CLARIFICATION");
        if(state=="INSUFFICIENT_FOR_REQUEST"&&result.TryGetProperty("requestedAnswerKind",out var kind)&&kind.GetString()=="THREAT_CLASSIFICATION")return new("I cannot determine maliciousness from the recorded evidence. The current contracts support recorded properties, connections, provenance and review priorities, but not qualified malware classification. No alternative investigation was executed.",Array.Empty<SmithMetric>(),0,"DETERMINISTIC_PROTECTION_DECISION");
        return new(state switch {"BLOCK"=>"This request is outside the permitted read-only investigation scope. No alternative operation was substituted.","INSUFFICIENT" or "INSUFFICIENT_FOR_REQUEST"=>"The admitted evidence and supported investigation contracts do not establish the requested conclusion. No alternative operation was substituted.","CANCELLED"=>"Cancellation or timeout ended this UI request without an answer being promoted. Execution details must establish worker termination; no automatic retry was performed.",_=>code switch {"MODEL_OUTPUT_TOKEN_LIMIT"=>"The model reached its output token limit. Execution details identify the observed stage. No automatic retry was performed.","PRODUCT_SCOPE_LIMIT"=>"The automatic execution limit has been reached. Opt in to a new bounded scope before automatic execution.","PRODUCT_SCOPE_EXPIRED_OR_REVOKED"=>"The automatic scope expired or was revoked. Review and renew authorization before automatic execution.","PRODUCT_SCOPE_SNAPSHOT_CHANGED"=>"The active snapshot differs from the authorized scope. A new snapshot-bound authorization is required.",_=>"The local investigation could not complete. Check the local runtime, model and active snapshot. No answer was promoted and no retry was performed."}},Array.Empty<SmithMetric>(),0,"DETERMINISTIC_TECHNICAL_STATUS");
    }
    static bool IsConfirmedZero(JsonElement result,string code)
    {
        return result.GetProperty("state").GetString()=="INSUFFICIENT"&&code.StartsWith("NO_RECORDED_FACTS:",StringComparison.Ordinal)
            &&result.TryGetProperty("plan",out var plan)&&plan.ValueKind==JsonValueKind.Object&&plan.TryGetProperty("operation",out var op)&&op.GetString()=="NEIGHBORS"
            &&result.TryGetProperty("queriedSubject",out var subject)&&subject.ValueKind==JsonValueKind.String
            &&result.TryGetProperty("queriedDirection",out var direction)&&direction.GetString() is "IN" or "OUT" or "BOTH"
            &&result.TryGetProperty("executionDiagnostics",out var diagnostics)&&diagnostics.ValueKind==JsonValueKind.Object
            &&diagnostics.TryGetProperty("retrieval",out var retrieval)&&retrieval.ValueKind==JsonValueKind.Object
            &&retrieval.TryGetProperty("status",out var status)&&status.GetString()=="HOST_ADMITTED"
            &&retrieval.TryGetProperty("factCount",out var count)&&count.ValueKind==JsonValueKind.Number&&count.TryGetInt32(out var number)&&number==0;
    }
    // Display-only English projection. Original payloads and private receipts are never rewritten.
    internal static object? EnglishDetails(JsonElement value,string? key=null)
    {
        if(value.ValueKind==JsonValueKind.Object)return value.EnumerateObject().Where(p=>p.Name!="summary").ToDictionary(p=>p.Name,p=>EnglishDetails(p.Value,p.Name));
        if(value.ValueKind==JsonValueKind.Array)return value.EnumerateArray().Select(v=>EnglishDetails(v)).ToArray();
        if(key=="reason"&&value.ValueKind==JsonValueKind.String){string text=value.GetString()!;return Regex.Match(text,"^[A-Z][A-Z0-9_]*").Value is {Length:>0} code?code:"Original diagnostic retained in local evidence; see the English response explanation.";}
        return value.ValueKind switch {JsonValueKind.String=>value.GetString(),JsonValueKind.True=>true,JsonValueKind.False=>false,JsonValueKind.Null=>null,_=>value.Clone()};
    }
}
