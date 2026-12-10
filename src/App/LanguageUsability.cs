using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;
// Bounded local grammar extension. Existing backend evidence questions are never rewritten.
internal static class LanguageUsability
{
    internal const string PolicySha="198d16b6b4403424da780cb111c624f1d2a0e8e0954fdb3d28b326dd868fdea7";
    const string Version="wps.smith.semantic-policy/1.3.0";
    static JsonElement J(object x)=>JsonSerializer.SerializeToElement(x);
    static string Hash(JsonElement x)=>SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(x));
    static string Lower(string s)=>new(s.Select(c=>c>='A'&&c<='Z'?(char)(c+32):c).ToArray());
    static string Normalize(string q)=>Regex.Replace(Lower(q),"[ \\t\\r\\n]+"," ").Trim(' ','.','?','!').Replace("what's ","what is ").Replace("what’s ","what is ");
    static Match Match(string text,string pattern,bool full=true)=>Regex.Match(text,full?"\\A(?:"+pattern+")\\z":"\\A(?:"+pattern+")",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    static JsonElement Load()
    {
        using var stream=typeof(LanguageUsability).Assembly.GetManifestResourceStream("SmithLanguagePolicy")??throw new InvalidOperationException("SEMANTIC_EVALUATION_UNAVAILABLE");using var bytes=new MemoryStream();stream.CopyTo(bytes);var raw=bytes.ToArray();SemanticIntentAdmission.Need(SemanticIntentAdmission.Hash(raw)==PolicySha);var p=SemanticIntentAdmission.Strict(raw);SemanticIntentAdmission.Need(p.GetProperty("version").GetString()==Version&&p.GetProperty("extends").GetProperty("sha256").GetString()==SchemaSemanticAwareness.PolicySha&&p.GetProperty("catalogSha256").GetString()==SchemaSemanticAwareness.CatalogSha);return p;
    }
    static string? SchemaQuestion(string q,JsonElement p)
    {
        foreach(var pattern in p.GetProperty("schemaGrammar").EnumerateArray())
        {var m=Match(Normalize(q),pattern.GetString()!);if(m.Success)return "Explain "+(m.Groups[1].Success&&m.Groups[1].Value!="term"?m.Groups[1].Value+" ":"")+m.Groups[2].Value+(m.Groups[3].Success?" on "+m.Groups[3].Value:"")+".";}
        return null;
    }
    static string? GraphQuestion(string q,JsonElement p)=>p.GetProperty("graphRules").EnumerateArray().Where(r=>Match(Normalize(q),r.GetProperty("pattern").GetString()!).Success).Select(r=>r.GetProperty("canonicalQuestion").GetString()).FirstOrDefault();
    static Dictionary<string,object?> Rebind(Dictionary<string,object?> d,string q,JsonElement p,string? rule=null)=>new(d){["contractVersion"]=p.GetProperty("intentVersion").GetString(),["policyVersion"]=Version,["policySha256"]=PolicySha,["questionSha256"]=SemanticIntentAdmission.QuestionHash(q),["ruleId"]=rule??d["ruleId"]};
    internal static Dictionary<string,object?> Evaluate(string q,IEnumerable<string> referenceIds)
    {
        var ids=referenceIds.ToArray();var p=Load();var old=SchemaSemanticAwareness.Evaluate(q,ids);string t=Normalize(q);if((string)old["disposition"]! == "BLOCK")return old;
        Dictionary<string,object?> Candidate(string reason,string disposition="CLARIFY")=>Rebind(new(old){["operationIntent"]=disposition=="CLARIFY"?"UNKNOWN":"COMPOUND",["productDomain"]=reason=="ANSWER_FAMILY_REQUIRED"?"EVIDENCE_INVESTIGATION":"APPROVED_DERIVED_VIEW",["referenceStatus"]="NOT_APPLICABLE",["contractCompatibility"]=disposition=="CLARIFY"?"CLARIFICATION_REQUIRED":"NOT_APPLICABLE",["disposition"]=disposition,["reason"]=reason,["requestedAnswerFamily"]=disposition=="CLARIFY"?"UNRESOLVED":"NOT_APPLICABLE",["subjectId"]=null,["direction"]="NOT_APPLICABLE"},q,p,"language-"+Lower(reason));
        if(Match(t,p.GetProperty("prohibitionPrefix").GetString()!,false).Success&&Regex.IsMatch(t,p.GetProperty("prohibitionPattern").GetString()!,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100)))return Candidate("READ_ONLY_QUESTIONS_ONLY","BLOCK");
        if((string)old["ruleId"]! != "unresolved")return (string)old["requestedAnswerFamily"]! == SchemaSemanticAwareness.Family?Rebind(old,q,p):old;
        foreach(var pair in new[]{("recordsPattern","GRAPH_RECORD_KIND_AMBIGUOUS"),("visiblePattern","VISIBLE_COUNT_UNSUPPORTED"),("vaguePattern","ANSWER_FAMILY_REQUIRED")})if(Match(t,p.GetProperty(pair.Item1).GetString()!).Success)return Candidate(pair.Item2);
        var normalized=SchemaSemanticAwareness.Evaluate(t,ids);if((string)normalized["ruleId"]! != "unresolved"&&(string)normalized["requestedAnswerFamily"]! != SchemaSemanticAwareness.Family&&(string)normalized["disposition"]! != "ADMIT")return Rebind(normalized,q,p);
        string? canonical=GraphQuestion(q,p);if(canonical is not null)return Rebind(SemanticIntentAdmission.Evaluate(canonical,ids),q,p,"language-graph-paraphrase");
        canonical=SchemaQuestion(q,p);return canonical is null?old:Rebind(SchemaSemanticAwareness.Evaluate(canonical,ids),q,p);
    }
    internal static string? Clarification(Dictionary<string,object?> d)=>Load().GetProperty("clarifications").TryGetProperty((string)d["reason"]!,out var text)?text.GetString():null;
    static void Validate(string q,IEnumerable<string> ids,JsonElement intent)=>SemanticIntentAdmission.Need(SemanticIntentAdmission.Canonical(J(Evaluate(q,ids))).SequenceEqual(SemanticIntentAdmission.Canonical(intent)));
    internal static JsonElement ResolveSchema(string q,SchemaDefinitionCapture capture,JsonElement intent)
    {
        var p=Load();var ids=capture.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).ToArray();Validate(q,ids,intent);string canonical=SchemaQuestion(q,p)??throw new InvalidOperationException("SEMANTIC_BINDING_INVALID");var response=SchemaSemanticAwareness.Resolve(canonical,capture,J(SchemaSemanticAwareness.Evaluate(canonical,ids)));var a=response.EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)x.Value);a["semanticIntent"]=intent;
        if(response.GetProperty("resolutionStatus").GetString()=="CLARIFY"&&intent.GetProperty("reason").GetString()=="SCHEMA_TERM_CONTEXT_REQUIRED")
        {
            // Suggestions come from the same trusted catalog; owner context is never guessed.
            var match=p.GetProperty("schemaGrammar").EnumerateArray().Select(g=>Match(Normalize(q),g.GetString()!)).First(m=>m.Success);string term=match.Groups[2].Value.Trim('"','\'','“','”','‘','’');string? owner=match.Groups[3].Success?match.Groups[3].Value.Trim('"','\'','“','”','‘','’'):null;string kind=p.GetProperty("kinds").TryGetProperty(match.Groups[1].Value,out var k)?k.GetString()!:"ANY";
            using var stream=typeof(LanguageUsability).Assembly.GetManifestResourceStream("EvidenceSchemaSemanticCatalog")!;using var bytes=new MemoryStream();stream.CopyTo(bytes);SemanticIntentAdmission.Need(SemanticIntentAdmission.Hash(bytes.ToArray())==SchemaSemanticAwareness.CatalogSha);var catalog=SemanticIntentAdmission.Strict(bytes.ToArray());var options=new List<string>();
            foreach(var d in catalog.GetProperty("definitions").EnumerateArray())
            {
                string dk=d.GetProperty("kind").GetString()!,dt=d.GetProperty("canonicalTerm").GetString()!,context=d.GetProperty("owner").GetString()??"";if((kind!="ANY"&&kind!=dk)||(owner is not null&&Lower(context)!=owner)||(Lower(dt)!=term&&!d.GetProperty("aliases").EnumerateArray().Any(v=>Lower(v.GetString()!)==term)))continue;
                if(context!=""&&dk is "PROPERTY" or "ENUM_VALUE")options.Add("Explain "+(dk=="PROPERTY"?"property":"enumeration value")+" "+dt+" on "+context+".");
            }
            if(options.Count>0)a["text"]="Please specify the registered term context. Supported formulations: "+string.Join(" | ",options.Distinct().Order(StringComparer.Ordinal));
        }
        var b=response.GetProperty("schemaBinding").EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)x.Value);b["contractVersion"]=p.GetProperty("bindingVersion").GetString();b["questionSha256"]=SemanticIntentAdmission.QuestionHash(q);b["semanticIntentSha256"]=Hash(intent);b["policySha256"]=PolicySha;a["schemaBinding"]=b;a["schemaBindingSha256"]=Hash(J(b));return J(a);
    }
    internal static JsonElement GraphBinding(string q,JsonElement intent,JsonElement snapshot,JsonElement graph)
    {
        var p=Load();Validate(q,graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!),intent);string canonical=GraphQuestion(q,p)??throw new InvalidOperationException("SEMANTIC_BINDING_INVALID");return J(new{contractVersion=p.GetProperty("languageBindingVersion").GetString(),questionSha256=SemanticIntentAdmission.QuestionHash(q),semanticIntentSha256=Hash(intent),policySha256=PolicySha,canonicalQuestionSha256=SemanticIntentAdmission.QuestionHash(canonical),snapshot,captureSha256=Hash(J(new{snapshot,graph,scopeKind="FULL_SNAPSHOT_CONTEXT"}))});
    }
    internal static JsonElement ResolveGraph(string q,GraphContextCapture capture,JsonElement intent)
    {
        string? canonical=GraphQuestion(q,Load());if(intent.GetProperty("policySha256").GetString()!=PolicySha||canonical is null)return GraphContextResolver.Resolve(q,capture,intent);
        var original=GraphContextResolver.Resolve(canonical,capture,J(SemanticIntentAdmission.Evaluate(canonical,capture.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!))));if(original.GetProperty("state").GetString()!="DERIVED_VIEW_ANSWER")return original;var binding=GraphBinding(q,intent,capture.Snapshot,capture.Graph);var result=original.EnumerateObject().ToDictionary(v=>v.Name,v=>(object?)v.Value);result["semanticIntent"]=intent;result["languageBinding"]=binding;result["semanticViewBinding"]=Hash(binding);return J(result);
    }
}
