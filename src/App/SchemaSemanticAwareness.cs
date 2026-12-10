using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;
internal sealed record SchemaDefinitionCapture(string SchemaIdentity,JsonElement Snapshot,JsonElement Graph);
// Pure companion to the existing frozen catalog; no dataset admission or runtime operations.
internal static class SchemaSemanticAwareness
{
    internal const string CatalogSha="91c8a1283aba6021709db667bc20c98ce2b905dfddca4d117b93c4be63679a62";
    internal const string PolicySha="e634731b03d9657cd760fb4b8f367e8fa9f38b0a2c10b04c2c1dac1cda0d64b0";
    internal const string SchemaId="wps-evidencegraph-lab002-0.1.0";
    internal const string Family="SCHEMA_EXPLANATION";
    sealed record Query(string Kind,string Term,string? Owner);
    static string Lower(string s)=>new(s.Select(c=>c>='A'&&c<='Z'?(char)(c+32):c).ToArray());
    static JsonElement J(object? x)=>JsonSerializer.SerializeToElement(x);
    static string Hash(JsonElement x)=>SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(x));
    static (JsonElement Policy,JsonElement Catalog) Load()
    {
        JsonElement Read(string resource,string hash)
        {
            using var input=typeof(SchemaSemanticAwareness).Assembly.GetManifestResourceStream(resource)??throw new InvalidOperationException("SCHEMA_CATALOG_UNAVAILABLE");using var bytes=new MemoryStream();input.CopyTo(bytes);var raw=bytes.ToArray();SemanticIntentAdmission.Need(SemanticIntentAdmission.Hash(raw)==hash);return SemanticIntentAdmission.Strict(raw);
        }
        var p=Read("SmithSchemaSemanticPolicy",PolicySha);var c=Read("EvidenceSchemaSemanticCatalog",CatalogSha);
        SemanticIntentAdmission.Need(p.GetProperty("version").GetString()=="wps.smith.semantic-policy/1.2.0"&&p.GetProperty("catalogSha256").GetString()==CatalogSha&&p.GetProperty("extends").GetProperty("sha256").GetString()==SemanticIntentAdmission.PolicySha);
        SemanticIntentAdmission.Need(c.GetProperty("version").GetString()==p.GetProperty("catalogVersion").GetString()&&c.GetProperty("schemaIdentity").GetString()==SchemaId&&p.GetProperty("schemaIdentity").GetString()==SchemaId);
        var ids=new HashSet<string>(StringComparer.Ordinal);var sources=c.GetProperty("sources").EnumerateArray().Select(s=>s.GetProperty("id").GetString()).ToHashSet();
        foreach(var d in c.GetProperty("definitions").EnumerateArray())
        {
            SemanticIntentAdmission.Need(ids.Add(d.GetProperty("id").GetString()!)&&new[]{"NODE_LABEL","RELATIONSHIP_TYPE","PROPERTY","ENUM_VALUE"}.Contains(d.GetProperty("kind").GetString())&&d.GetProperty("version").GetString()=="1.0.0"&&d.GetProperty("sourceIds").GetArrayLength()>0&&d.GetProperty("sourceIds").EnumerateArray().All(s=>sources.Contains(s.GetString())));
            SemanticIntentAdmission.Need(d.EnumerateObject().Select(v=>v.Name).Order().SequenceEqual(new[]{"id","version","canonicalTerm","kind","owner","field","aliases","definition","interpretation","limitations","sourceIds"}.Order()));
        }
        return (p,c);
    }
    static Query? Parse(string question,JsonElement p)
    {
        string t=Regex.Replace(Lower(question),"[ \\t\\r\\n]+"," ").Trim(' ','.','?','!');string? Token(string? v)=>string.IsNullOrEmpty(v)?null:"\"'“‘".Contains(v[0])?v[1..^1]:v;
        foreach(var pattern in p.GetProperty("grammar").EnumerateArray())
        {
            var match=Regex.Match(t,"\\A(?:"+pattern.GetString()+")\\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));if(!match.Success)continue;
            string key=match.Groups[1].Value;string kind=p.GetProperty("kinds").TryGetProperty(key,out var k)?k.GetString()!:"ANY";return new(kind,Token(match.Groups[2].Value)!,Token(match.Groups[3].Value));
        }
        return null;
    }
    static JsonElement[] Choices(Query q,JsonElement c)=>c.GetProperty("definitions").EnumerateArray().Where(d=>(q.Kind=="ANY"||q.Kind==d.GetProperty("kind").GetString())&&(q.Owner is null||Lower(d.GetProperty("owner").GetString()??"")==q.Owner)&&(q.Term==Lower(d.GetProperty("canonicalTerm").GetString()!)||d.GetProperty("aliases").EnumerateArray().Any(a=>Lower(a.GetString()!)==q.Term))).ToArray();
    internal static Dictionary<string,object?> Evaluate(string question,IEnumerable<string> referenceIds)
    {
        var ids=referenceIds.ToArray();var old=SemanticIntentAdmission.Evaluate(question,ids);var(p,c)=Load();
        if((string)old["disposition"]! == "BLOCK"||(string)old["ruleId"]! != "unresolved")return old;
        string t=Lower(question).Trim();if(!Regex.IsMatch(t,"\\A(?:"+p.GetProperty("recognitionPrefix").GetString()+")",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100)))return old;
        Dictionary<string,object?> Candidate(string disposition,string reason,string operation="INSPECT",string family=Family)
        {
            var d=new Dictionary<string,object?>(old){["contractVersion"]=p.GetProperty("intentVersion").GetString(),["policyVersion"]=p.GetProperty("version").GetString(),["policySha256"]=PolicySha,["operationIntent"]=operation,["productDomain"]="APPROVED_SCHEMA_CONTEXT",["referenceStatus"]="NOT_APPLICABLE",["contractCompatibility"]=disposition=="ADMIT"?"SUPPORTED":disposition=="CLARIFY"?"CLARIFICATION_REQUIRED":"NOT_APPLICABLE",["disposition"]=disposition,["reason"]=reason,["requestedAnswerFamily"]=family,["subjectId"]=null,["direction"]="NOT_APPLICABLE",["ruleId"]=disposition=="ADMIT"?"schema-explanation":"schema-"+Lower(reason)};return d;
        }
        if(Regex.IsMatch(t,p.GetProperty("mutationExecutionPattern").GetString()!,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100)))return Candidate("BLOCK","READ_ONLY_QUESTIONS_ONLY","COMPOUND","NOT_APPLICABLE");
        var q=Parse(question,p);if(q is null)return old;
        if(q.Kind=="ANY"&&ids.Any(id=>Lower(id)==q.Term))return Candidate("CLARIFY","INSTANCE_REFERENCE_NOT_SCHEMA_TERM");var found=Choices(q,c);
        if(found.Length>1||(q.Owner is null&&(q.Kind is "PROPERTY" or "ENUM_VALUE"||found.Any(d=>d.GetProperty("kind").GetString() is "PROPERTY" or "ENUM_VALUE"))))return Candidate("CLARIFY","SCHEMA_TERM_CONTEXT_REQUIRED");
        return Candidate("ADMIT","SCHEMA_DEFINITION_LOOKUP");
    }
    internal static JsonElement Resolve(string question,SchemaDefinitionCapture capture,JsonElement admittedIntent)
    {
        var(p,c)=Load();var graph=capture.Graph;var snapshot=capture.Snapshot;var nodes=graph.GetProperty("nodes").EnumerateArray().ToArray();var edges=graph.GetProperty("edges").EnumerateArray().ToArray();var ids=nodes.Select(n=>n.GetProperty("id").GetString()!).ToArray();var d=Evaluate(question,ids);
        SemanticIntentAdmission.Need(SemanticIntentAdmission.Canonical(J(d)).SequenceEqual(SemanticIntentAdmission.Canonical(admittedIntent))&&(string)d["requestedAnswerFamily"]! == Family&&(string)d["disposition"]! != "BLOCK");var q=Parse(question,p)??throw new InvalidOperationException("SCHEMA_REQUEST_INVALID");JsonElement? definition=null;bool? present=null;string status="UNAVAILABLE",reason="UNSUPPORTED_EVIDENCE_SCHEMA",text;
        if(capture.SchemaIdentity!=SchemaId)text="No verified schema definition is available for this unsupported evidence-schema identity/version.";
        else
        {
            SemanticIntentAdmission.Need(snapshot.GetProperty("revision").GetInt64()>=0&&!string.IsNullOrEmpty(snapshot.GetProperty("corpus_id").GetString())&&!string.IsNullOrEmpty(snapshot.GetProperty("snapshot_id").GetString()));string hash=snapshot.GetProperty("snapshot_sha256").GetString()!;
            SemanticIntentAdmission.Need(Regex.IsMatch(hash,"\\A[a-f0-9]{64}\\z")&&graph.GetProperty("snapshotSha256").GetString()==hash&&ids.Distinct(StringComparer.Ordinal).Count()==ids.Length&&edges.All(e=>ids.Contains(e.GetProperty("source").GetString()!)&&ids.Contains(e.GetProperty("target").GetString()!)&&e.GetProperty("type").ValueKind==JsonValueKind.String));var found=Choices(q,c);
            bool Label(JsonElement n,string label)=>n.GetProperty("labels").EnumerateArray().Any(v=>v.GetString()==label);
            if((string)d["disposition"]! == "CLARIFY")
            {
                status="CLARIFY";reason=(string)d["reason"]!;text=reason=="INSTANCE_REFERENCE_NOT_SCHEMA_TERM"?"That is an instance identifier, not a schema concept. Ask about its recorded evidence using its ID.":"Please specify the term kind and its node-label context, for example: Explain property status on CheckObservation.";
            }
            else if(found.Length==1)
            {
                definition=found[0];var def=definition.Value;status="DEFINED";reason="VERIFIED_CATALOG_DEFINITION";string kind=def.GetProperty("kind").GetString()!,term=def.GetProperty("canonicalTerm").GetString()!,owner=def.GetProperty("owner").GetString()??"";
                present=kind switch{"NODE_LABEL"=>nodes.Any(n=>Label(n,term)),"RELATIONSHIP_TYPE"=>edges.Any(e=>e.GetProperty("type").GetString()==term),"PROPERTY"=>nodes.Any(n=>Label(n,owner)&&n.GetProperty("props").TryGetProperty(term,out _)),_=>nodes.Any(n=>Label(n,owner)&&n.GetProperty("props").TryGetProperty(def.GetProperty("field").GetString()!,out var v)&&v.ValueKind==JsonValueKind.String&&v.GetString()==term)};
                string sources=string.Join(", ",def.GetProperty("sourceIds").EnumerateArray().Select(key=>c.GetProperty("sources").EnumerateArray().Single(s=>s.GetProperty("id").GetString()==key.GetString()).GetProperty("reference").GetString()));
                text=term+": "+def.GetProperty("definition").GetString()+" "+def.GetProperty("interpretation").GetString()+"\n\n"+string.Join(" ",def.GetProperty("limitations").EnumerateArray().Select(v=>v.GetString()))+"\n\nThis term is defined by the applicable evidence schema. "+(present==true?"It is present in the captured admitted graph.":"It is not observed in the captured admitted graph; the schema definition still applies.")+"\n\nSource: trusted evidence-schema semantic catalog "+c.GetProperty("version").GetString()+"; "+sources+".";
            }
            else
            {
                bool Eq(string v)=>Lower(v)==q.Term;present=((q.Kind is "ANY" or "NODE_LABEL")&&nodes.Any(n=>n.GetProperty("labels").EnumerateArray().Any(v=>Eq(v.GetString()!))))||((q.Kind is "ANY" or "RELATIONSHIP_TYPE")&&edges.Any(e=>Eq(e.GetProperty("type").GetString()!)));if(q.Owner is not null&&(q.Kind is "ANY" or "PROPERTY"))present=present==true||nodes.Any(n=>n.GetProperty("labels").EnumerateArray().Any(l=>Lower(l.GetString()!)==q.Owner)&&n.GetProperty("props").EnumerateObject().Any(v=>Eq(v.Name)));
                if(q.Kind=="ENUM_VALUE")present=null;reason="UNREGISTERED_SCHEMA_TERM";text=present==true?"The term is structurally present in the captured admitted graph, but no verified semantic definition is registered for it in the applicable schema catalog.":"No verified semantic definition is registered for this term in the applicable schema catalog.";
            }
        }
        var binding=new{contractVersion=p.GetProperty("bindingVersion").GetString(),questionSha256=SemanticIntentAdmission.QuestionHash(question),semanticIntentSha256=Hash(J(d)),policySha256=PolicySha,catalogSha256=CatalogSha,schemaIdentity=capture.SchemaIdentity,definitionId=definition?.GetProperty("id").GetString(),definitionVersion=definition?.GetProperty("version").GetString(),definitionSha256=definition.HasValue?Hash(definition.Value):null,snapshot,captureSha256=Hash(J(new{schemaIdentity=capture.SchemaIdentity,snapshot,graph}))};
        return J(new{state="SCHEMA_EXPLANATION",resolutionStatus=status,reason,text,definition,definedBySchema=definition.HasValue,presentInCapturedGraph=present,semanticIntent=d,context=new{schemaIdentity=capture.SchemaIdentity,catalogVersion=c.GetProperty("version").GetString(),catalogSha256=CatalogSha,scopeKind="FULL_ADMITTED_SNAPSHOT_SCHEMA_CONTEXT",snapshot,backendRetrieval="NOT_PERFORMED",backendAuthorizationConsumption=0,answerEvidence="NOT_ASSERTED"},schemaBinding=binding,schemaBindingSha256=Hash(J(binding)),promote=false});
    }
}
