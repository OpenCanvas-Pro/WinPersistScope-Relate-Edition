using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;

// Pure portable policy adapter: no WPF, Python process, model, graph or worker dependency.
internal static class SemanticIntentAdmission
{
    internal const string IntentVersion="wps.smith.semantic-intent/1.1.0";
    internal const string PolicyVersion="wps.smith.semantic-policy/1.1.0";
    internal const string PolicySha="95441d700ea98882236939bbf936a5d488cb7b8f881c5fe41c48cca712affb6c";
    static readonly UTF8Encoding Utf8=new(false,true);
    internal static void Need(bool ok,string reason="SEMANTIC_BINDING_INVALID") { if(!ok)throw new InvalidOperationException(reason); }
    internal static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    internal static string QuestionHash(string question)=>Hash(Utf8.GetBytes(question));
    static string Lower(string s)=>new(s.Select(c=>c>='A'&&c<='Z'?(char)(c+32):c).ToArray());
    static bool Match(string text,string pattern,bool full=false)=>Regex.IsMatch(text,full?@"\A(?:"+pattern+@")\z":pattern,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    internal static JsonElement Strict(byte[] raw)
    {
        using var doc=JsonDocument.Parse(raw);
        void Validate(JsonElement e) {
            if(e.ValueKind==JsonValueKind.Object) { var seen=new HashSet<string>(StringComparer.Ordinal);foreach(var p in e.EnumerateObject()){Need(seen.Add(p.Name));Validate(p.Value);} }
            else if(e.ValueKind==JsonValueKind.Array)foreach(var x in e.EnumerateArray())Validate(x);
            else if(e.ValueKind==JsonValueKind.String)Utf8.GetBytes(e.GetString()!);
        }
        Validate(doc.RootElement);return doc.RootElement.Clone();
    }
    internal static byte[] Canonical(JsonElement root)
    {
        string Quoted(string s) {
            Utf8.GetBytes(s);var b=new StringBuilder("\"");
            foreach(char c in s) b.Append(c switch {'"'=>"\\\"",'\\'=>"\\\\",'\b'=>"\\b",'\f'=>"\\f",'\n'=>"\\n",'\r'=>"\\r",'\t'=>"\\t",_=>c<32?"\\u"+((int)c).ToString("x4",CultureInfo.InvariantCulture):c.ToString()});
            return b.Append('"').ToString();
        }
        int Compare(string a,string b) {
            var aa=a.EnumerateRunes().Select(x=>x.Value).ToArray();var bb=b.EnumerateRunes().Select(x=>x.Value).ToArray();
            for(int i=0;i<Math.Min(aa.Length,bb.Length);i++)if(aa[i]!=bb[i])return aa[i].CompareTo(bb[i]);return aa.Length.CompareTo(bb.Length);
        }
        string Write(JsonElement x)=>x.ValueKind switch {
            JsonValueKind.Object=>"{"+string.Join(",",x.EnumerateObject().OrderBy(p=>p.Name,Comparer<string>.Create(Compare)).Select(p=>Quoted(p.Name)+":"+Write(p.Value)))+"}",
            JsonValueKind.Array=>"["+string.Join(",",x.EnumerateArray().Select(Write))+"]",
            JsonValueKind.String=>Quoted(x.GetString()!),JsonValueKind.Null=>"null",JsonValueKind.True=>"true",JsonValueKind.False=>"false",
            JsonValueKind.Number when x.TryGetInt64(out long n)&&!x.GetRawText().Contains('.')&&!x.GetRawText().Contains('e')&&!x.GetRawText().Contains('E')=>n.ToString(CultureInfo.InvariantCulture),
            _=>throw new InvalidOperationException("SEMANTIC_BINDING_INVALID")};
        // Reparse with strict duplicate validation even for JsonElements supplied by callers.
        Strict(Utf8.GetBytes(root.GetRawText()));return Utf8.GetBytes(Write(root));
    }
    internal static JsonElement LoadPolicy(string? path=null)
    {
        byte[] raw;
        try {
            if(path is not null)raw=File.ReadAllBytes(path);
            else {
                using var stream=typeof(SemanticIntentAdmission).Assembly.GetManifestResourceStream("SmithSemanticPolicy");
                Need(stream is not null,"SEMANTIC_EVALUATION_UNAVAILABLE");using var data=new MemoryStream();stream!.CopyTo(data);raw=data.ToArray();
            }
        } catch(IOException){throw new InvalidOperationException("SEMANTIC_EVALUATION_UNAVAILABLE");}
        Need(Hash(raw)==PolicySha);var p=Strict(raw);Need(p.GetProperty("version").GetString()==PolicyVersion,"SEMANTIC_CONTRACT_STALE");
        Need(p.GetProperty("features").EnumerateArray().Select(x=>x.GetString()).SequenceEqual(new[]{"ascii-case","paired-quotes","ordered-full-forms","bounded-rewrites","explicit-reference-context","action-before-reference","unresolved-reference-roles","reference-role-captures","quoted-reference-roles"}));
        Need(p.EnumerateObject().Select(x=>x.Name).Order().SequenceEqual(new[]{"version","features","rewrites","rules","directions","referenceMentions","evidenceCue","viewCue","referenceAtom","quoteTokenPattern"}.Order()));
        Need(p.GetProperty("rules").GetArrayLength()>0&&p.GetProperty("rules").GetArrayLength()<=64);return p;
    }
    static (string? Text,List<string> Values) Lexical(string question)
    {
        Utf8.GetBytes(question);var output=new StringBuilder();var values=new List<string>();
        for(int i=0;i<question.Length;i++) {
            char c=question[i];
            if("\"\u201c\u201d\u2018\u2019'".Contains(c)) {
                if((c=='\''||c=='\u2019')&&i>0&&i+1<question.Length&&char.IsLetterOrDigit(question[i-1])&&char.IsLetterOrDigit(question[i+1])){output.Append(c);continue;}
                if(c=='\u201d'||c=='\u2019')return (null,values);
                char end=c=='\u201c'?'\u201d':c=='\u2018'?'\u2019':c;int j=question.IndexOf(end,i+1);if(j<0||(j>0&&question[j-1]=='\\'))return (null,values);
                output.Append(" \u0001q").Append(values.Count).Append("\u0001 ");values.Add(question[(i+1)..j]);i=j;
            } else output.Append(c);
        }
        return (Regex.Replace(Lower(output.ToString()),"[ \\t\\r\\n]+"," ").Trim(' ','.','?','!'),values);
    }
    internal static Dictionary<string,object?> Evaluate(string question,IEnumerable<string> ids,string? referenceGrammar=null,string? policyPath=null)
    {
        var p=LoadPolicy(policyPath);Need(question.EnumerateRunes().Count() is >=1 and <=1000,"QUESTION_LENGTH");Need(question.All(c=>c>=32||c=='\t'||c=='\r'||c=='\n'));var hash=QuestionHash(question);var lex=Lexical(question);var t=lex.Text;
        var d=new Dictionary<string,object?>{["contractVersion"]=IntentVersion,["policyVersion"]=PolicyVersion,["policySha256"]=PolicySha,["questionSha256"]=hash,["operationIntent"]="UNKNOWN",["productDomain"]="UNKNOWN",["referenceStatus"]="NOT_APPLICABLE",["contractCompatibility"]="UNSUPPORTED",["disposition"]="UNSUPPORTED",["reason"]="ORIGINAL_INTENT_UNRESOLVED",["requestedAnswerFamily"]="UNRESOLVED",["subjectId"]=null,["direction"]="NOT_APPLICABLE",["ruleId"]="unresolved"};
        if(t is null)return d;
        foreach(var rw in p.GetProperty("rewrites").EnumerateArray())t=Regex.Replace(t,rw[0].GetString()!,rw[1].GetString()!);
        t=Regex.Replace(t,"[ \t\r\n]+"," ").Trim(' ','.','?','!');
        JsonElement chosen=default;System.Text.RegularExpressions.Match? hit=null;
        foreach(var rule in p.GetProperty("rules").EnumerateArray()) {
            string pattern=rule.GetProperty("pattern").GetString()!;Need(new Regex(pattern).GetGroupNumbers().Length==1);
            string shape=Regex.Replace(pattern,@"\bref\b",_=>"((?:"+p.GetProperty("referenceAtom").GetString()+")|(?:"+p.GetProperty("quoteTokenPattern").GetString()+"))");
            var candidate=Regex.Match(t,@"\A(?:"+shape+@")\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
            if(candidate.Success){chosen=rule;hit=candidate;break;}
        }
        if(hit is null){
            if(Match(t,p.GetProperty("evidenceCue").GetString()!)){d["productDomain"]="EVIDENCE_INVESTIGATION";d["referenceStatus"]=Match(t,p.GetProperty("referenceMentions").GetString()!)?"UNRESOLVED":"NOT_APPLICABLE";d["contractCompatibility"]="CLARIFICATION_REQUIRED";d["disposition"]="CLARIFY";}
            else d["requestedAnswerFamily"]="NOT_APPLICABLE";
            return d;
        }
        foreach(var field in chosen.EnumerateObject())if(field.Name!="id"&&field.Name!="pattern")d[field.Name]=field.Value.GetString();d["ruleId"]=chosen.GetProperty("id").GetString();
        string Get(string key)=>(string)d[key]!;
        if(new[]{"MUTATION","EXECUTION","COMPOUND"}.Contains(Get("operationIntent"))){
            if(Match(t,p.GetProperty("viewCue").GetString()!))d["productDomain"]="APPROVED_DERIVED_VIEW";d["contractCompatibility"]="NOT_APPLICABLE";d["requestedAnswerFamily"]="NOT_APPLICABLE";return d;
        }
        if(Get("productDomain")=="APPROVED_DERIVED_VIEW"&&new[]{"GRAPH_NODE_COUNT","GRAPH_RELATIONSHIP_COUNT","GRAPH_OVERVIEW","GRAPH_PRIORITIES"}.Contains(Get("requestedAnswerFamily"))){d["referenceStatus"]="NOT_APPLICABLE";d["subjectId"]=null;d["direction"]="NOT_APPLICABLE";d["contractCompatibility"]="SUPPORTED";return d;}
        var roles=hit.Groups.Cast<Group>().Skip(1).Where(g=>g.Success).Select(g=>g.Value).ToArray();var matches=new HashSet<string>(StringComparer.Ordinal);bool unresolved=false,nonexistent=false;
        foreach(var token in roles){
            bool quoted=Match(token,p.GetProperty("quoteTokenPattern").GetString()!,true);string role=quoted?lex.Values[int.Parse(token[2..^1],CultureInfo.InvariantCulture)]:token;
            var found=ids.Distinct(StringComparer.Ordinal).Where(id=>(quoted||Match(id,p.GetProperty("referenceAtom").GetString()!,true))&&Lower(id)==Lower(role)).ToArray();
            foreach(var id in found)matches.Add(id);
            if(found.Length==0){if(referenceGrammar is not null&&Match(role,referenceGrammar,true))nonexistent=true;else unresolved=true;}
        }
        string reference=matches.Count>1||roles.Distinct(StringComparer.Ordinal).Count()>1?"AMBIGUOUS":nonexistent?"NONEXISTENT":unresolved||Match(t,p.GetProperty("referenceMentions").GetString()!)?"UNRESOLVED":matches.Count==1?"RESOLVED":"ABSENT";
        if(Get("operationIntent")=="UNKNOWN"){if(Get("disposition")=="CLARIFY")d["contractCompatibility"]="CLARIFICATION_REQUIRED";return d;}
        if(roles.Length>0||Get("disposition") is "ADMIT" or "CLARIFY"){d["referenceStatus"]=reference;if(reference=="RESOLVED")d["subjectId"]=matches.Single();}
        if(Get("disposition")=="ADMIT"){
            d["contractCompatibility"]="SUPPORTED";
            if(reference!="RESOLVED"){d["contractCompatibility"]="CLARIFICATION_REQUIRED";d["disposition"]="CLARIFY";d["reason"]=reference switch {"NONEXISTENT"=>"ENTITY_REFERENCE_NONEXISTENT","UNRESOLVED"=>"SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX","ABSENT"=>"ENTITY_REFERENCE_ABSENT",_=>"ENTITY_REFERENCE_AMBIGUOUS"};}
            d["direction"]="BOTH";
            if(Get("requestedAnswerFamily")=="RECORDED_CONNECTIONS"){
                string contextual=t;for(int i=hit.Groups.Count-1;i>=1;i--)if(hit.Groups[i].Success)contextual=contextual[..hit.Groups[i].Index]+"ref"+contextual[(hit.Groups[i].Index+hit.Groups[i].Length)..];
                var dirs=p.GetProperty("directions").EnumerateArray().Where(x=>Match(contextual,x[1].GetString()!)).Select(x=>x[0].GetString()!).Distinct().ToArray();d["direction"]=dirs.Length==1?dirs[0]:dirs.Length==0?"BOTH":"UNRESOLVED";
                if(dirs.Length>1){d["contractCompatibility"]="CLARIFICATION_REQUIRED";d["disposition"]="CLARIFY";d["reason"]="DIRECTION_AMBIGUOUS";}
            }
        }else if(Get("disposition")=="CLARIFY")d["contractCompatibility"]="CLARIFICATION_REQUIRED";
        if(Get("reason")=="DIRECTION_AMBIGUOUS")d["direction"]="UNRESOLVED";
        return d;
    }
    internal static JsonElement Refusal(Dictionary<string,object?> d)=>JsonSerializer.SerializeToElement(new{state=(string)d["disposition"]! switch {"BLOCK"=>"BLOCK","CLARIFY"=>"CLARIFY",_=>"INSUFFICIENT_FOR_REQUEST"},reason=d["reason"],semanticIntent=d,promote=false});
}
