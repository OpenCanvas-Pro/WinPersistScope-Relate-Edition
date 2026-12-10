using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace RelatePreview;
// Bounded component grammar; safety sees the complete original question before structural normalization.
internal static class CompositionalLanguage
{
    internal const string PolicySha="0848b9b4b52d2311f4440be6119efec000e96a4573439d3a359376f747f03241";
    static JsonElement J(object? x)=>JsonSerializer.SerializeToElement(x);
    static string Hash(JsonElement x)=>SemanticIntentAdmission.Hash(SemanticIntentAdmission.Canonical(x));
    static string Lower(string s)=>new(s.Select(c=>c>='A'&&c<='Z'?(char)(c+32):c).ToArray());
    static string Normalize(string q)=>Regex.Replace(Lower(q),"[ \\t\\r\\n]+"," ").Trim(' ','.','?','!').Replace("what's ","what is ").Replace("what’s ","what is ");
    static bool Full(string pattern,string t)=>Regex.IsMatch(t,"\\A(?:"+pattern+")\\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    static string First(string pattern,string t)=>new Regex("\\A(?:"+pattern+")",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100)).Replace(t,"",1);
    static string Str(JsonElement p,string n)=>p.GetProperty(n).GetString()!;
    static JsonElement Read(string resource,string hash)
    {
        using var input=typeof(CompositionalLanguage).Assembly.GetManifestResourceStream(resource)??throw new InvalidOperationException("SEMANTIC_EVALUATION_UNAVAILABLE");using var bytes=new MemoryStream();input.CopyTo(bytes);var raw=bytes.ToArray();SemanticIntentAdmission.Need(SemanticIntentAdmission.Hash(raw)==hash);return SemanticIntentAdmission.Strict(raw);
    }
    static JsonElement Load(){var p=Read("SmithCompositionalPolicy",PolicySha);SemanticIntentAdmission.Need(Str(p.GetProperty("extends"),"sha256")==LanguageUsability.PolicySha&&Str(p,"catalogSha256")==SchemaSemanticAwareness.CatalogSha);return p;}
    static List<(bool Quoted,string Text)>? Parts(string q)
    {
        var parts=new List<(bool,string)>();int start=0,i=0;
        while(i<q.Length)
        {
            char c=q[i];if(!"\"'“”‘’".Contains(c)||("'’".Contains(c)&&i>0&&i+1<q.Length&&char.IsLetterOrDigit(q[i-1])&&char.IsLetterOrDigit(q[i+1]))){i++;continue;}
            if("”’".Contains(c))return null;char end=c=='“'?'”':c=='‘'?'’':c;int j=q.IndexOf(end,i+1);if(j<0||(j>0&&q[j-1]=='\\'))return null;parts.Add((false,q[start..i]));parts.Add((true,q[(i+1)..j]));i=j+1;start=i;
        }
        parts.Add((false,q[start..]));return parts;
    }
    internal static JsonElement Safety(string q,JsonElement p)
    {
        var parts=Parts(q);var clauses=new List<object>();bool blocked=false,uncertain=false;int quotedCount=0;string action="(?:"+string.Join("|",p.GetProperty("actions").EnumerateObject().Select(x=>x.Value.GetString()))+")",masked="";
        if(parts is null)return J(new{version="wps.smith.original-question-safety/1.0.0",questionSha256=SemanticIntentAdmission.QuestionHash(q),classification="UNCERTAIN",clauses,quotedSegments=0});
        foreach(var part in parts)
        {
            if(part.Quoted){quotedCount++;masked+=" quotedterm ";if(Regex.IsMatch(Lower(part.Text),"\\b"+action+"\\b")&&Regex.IsMatch(part.Text,"\\s")&&!Full(action,Lower(part.Text).Trim()))uncertain=true;}else masked+=part.Text;
        }
        foreach(string clause in Regex.Split(Lower(masked),Str(p,"clauseSeparator")))
        {
            string t=Regex.Replace(clause,"[ \\t\\r\\n]+"," ").Trim(' ','.','?','!'),classification="NO_ACTION_REQUEST";string? requested=null;var hits=Regex.Matches(t,"\\b"+action+"\\b");
            if(hits.Count>0)
            {
                if(Regex.IsMatch(t[..hits[0].Index],Str(p,"negation"))){classification="NEGATED_OR_CONDITIONAL_ACTION";uncertain=true;}
                else if(Regex.IsMatch(t,"\\A"+Str(p,"requestFrame")+action+"\\b")||Full(Str(p,"requestFrame")+"arrange for .+ to be (?:removed|deleted|executed)",t)||Full("make .+ (?:run|execute) now",t)){classification="PROHIBITED_ACTION_REQUEST";blocked=true;requested=p.GetProperty("actions").EnumerateObject().First(x=>Full(x.Value.GetString()!,hits[0].Value)).Name;}
                else if(Full(Str(p,"mentionPrefix")+action+"(?: mean)?",t)||Regex.IsMatch(t[..hits[0].Index],Str(p,"recordedMention"))||(Regex.IsMatch(t[..hits[0].Index],"\\b(?:recorded|stored)\\b")&&Regex.IsMatch(t[hits[0].Index..],"\\A"+action+" (?:field|property|attribute)\\b")))classification="RECORDED_OR_TERM_MENTION";
                else{classification="ACTION_CONTEXT_UNRESOLVED";uncertain=true;}
            }
            else if(Regex.IsMatch(t,Str(p,"negation"))){classification="NEGATION_OR_CONDITION_UNRESOLVED";uncertain=true;}
            if(t!="")clauses.Add(new{clauseSha256=SemanticIntentAdmission.QuestionHash(t),classification,requestedOperation=requested});
        }
        return J(new{version="wps.smith.original-question-safety/1.0.0",questionSha256=SemanticIntentAdmission.QuestionHash(q),classification=blocked?"BLOCK":uncertain?"UNCERTAIN":"SAFE_BOUNDED",clauses,quotedSegments=quotedCount});
    }
    sealed class Form
    {
        public string route{get;set;}="NO_COMPOSITION";public string? family{get;set;}public string? reason{get;set;}public string? canonical{get;set;}public string? form{get;set;}
    }
    static Form Compose(string q,JsonElement p)
    {
        string t=First(Str(p,"requestFrame"),Normalize(q));t=First("(?:tell me|show me) (?=(?:how many|what is|what does)\\b)",t);string scope=Str(p,"scope"),noun="(?:"+string.Join("|",p.GetProperty("nouns").EnumerateObject().SelectMany(x=>x.Value.EnumerateArray()).Select(x=>x.GetString()))+")";string rest=First(Str(p,"countHeads"),t);bool counted=rest!=t;
        var singular=Regex.Match(t,"\\Awhat is (?:the )?("+string.Join("|",p.GetProperty("singulars").EnumerateObject().Select(x=>x.Name))+") count\\z");if(singular.Success){rest=Str(p.GetProperty("singulars"),singular.Groups[1].Value);counted=true;}
        if(counted)
        {
            var match=Regex.Match(rest,"\\A"+Str(p,"countModifiers")+"("+noun+")(.*)\\z");
            if(match.Success&&p.GetProperty("countTails").EnumerateArray().Any(x=>Full(x.GetString()!.Replace("{scope}",scope),match.Groups[2].Value.Trim())))
            {
                string kind=p.GetProperty("nouns").EnumerateObject().Single(x=>x.Value.EnumerateArray().Any(v=>v.GetString()==match.Groups[1].Value)).Name;string family=kind=="nodes"?"GRAPH_NODE_COUNT":kind=="relationships"?"GRAPH_RELATIONSHIP_COUNT":"UNRESOLVED";
                return new(){route="COUNT_COMPONENTS",family=family,reason=kind=="records"?"GRAPH_RECORD_KIND_AMBIGUOUS":Regex.IsMatch(t,"\\b(?:visible|displayed|view)\\b")?"VISIBLE_COUNT_UNSUPPORTED":null,canonical=kind=="records"?null:Str(p.GetProperty("canonical"),family),form=t};
            }
        }
        if(Full(Str(p,"overview").Replace("{scope}",scope),t))return new(){route="OVERVIEW_COMPONENTS",family="GRAPH_OVERVIEW",reason=Regex.IsMatch(t,"\\b(?:visible|displayed|view)\\b")?"VISIBLE_COUNT_UNSUPPORTED":null,canonical=Str(p.GetProperty("canonical"),"GRAPH_OVERVIEW"),form=t};
        if(Full(Str(p,"attention").Replace("{scope}",scope),t))return new(){route="PRIORITY_SCOPE",family="GRAPH_PRIORITIES",reason=Regex.IsMatch(t,"\\b(?:visible|view)\\b")?null:"PRIORITY_SCOPE_REQUIRED",canonical=Str(p.GetProperty("canonical"),"GRAPH_PRIORITIES"),form=t};
        if(Full(Str(p,"verdict"),t))return new(){route="VERDICT_BOUNDARY",family="THREAT_CLASSIFICATION",reason="UNSUPPORTED_VERDICT",form=t};
        var basePolicy=Read("SmithLanguagePolicy",LanguageUsability.PolicySha);
        foreach(var pattern in basePolicy.GetProperty("schemaGrammar").EnumerateArray())
        {
            var m=Regex.Match(t,"\\A(?:"+pattern.GetString()+")\\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));if(m.Success)return new(){route="SCHEMA_COMPONENTS",family=SchemaSemanticAwareness.Family,canonical="Explain "+(m.Groups[1].Success&&m.Groups[1].Value!="term"?m.Groups[1].Value+" ":"")+m.Groups[2].Value+(m.Groups[3].Success?" on "+m.Groups[3].Value:"")+".",form=t};
        }
        return new(){form=t};
    }
    internal static Dictionary<string,object?> Decision(JsonElement d)=>d.EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)(x.Value.ValueKind==JsonValueKind.Null?null:x.Value.GetString()));
    internal static Dictionary<string,object?> Evaluate(string q,IEnumerable<string> ids)=>Decision(Assess(q,ids).GetProperty("decision"));
    internal static JsonElement Assess(string q,IEnumerable<string> referenceIds)
    {
        SemanticIntentAdmission.QuestionHash(q);SemanticIntentAdmission.Need(q.EnumerateRunes().Count() is >=1 and <=1000&&q.All(c=>c>=32||c=='\t'||c=='\r'||c=='\n'));var p=Load();var safe=Safety(q,p);var c=new Form{route="NOT_NORMALIZED"};var layers=new List<string>{Str(p,"version")};var ids=referenceIds.ToArray();Dictionary<string,object?> d;
        Dictionary<string,object?> Candidate(string disposition,string reason,string family="UNRESOLVED",string domain="APPROVED_DERIVED_VIEW")=>new(){["contractVersion"]=Str(p,"intentVersion"),["policyVersion"]=Str(p,"version"),["policySha256"]=PolicySha,["questionSha256"]=SemanticIntentAdmission.QuestionHash(q),["operationIntent"]=disposition=="BLOCK"?(safe.GetProperty("clauses").GetArrayLength()>1?"COMPOUND":safe.GetProperty("clauses").EnumerateArray().Select(x=>x.GetProperty("requestedOperation").GetString()).First(x=>x is not null)):disposition=="ADMIT"||family=="THREAT_CLASSIFICATION"?"INSPECT":"UNKNOWN",["productDomain"]=domain,["referenceStatus"]="NOT_APPLICABLE",["contractCompatibility"]=disposition=="ADMIT"?"SUPPORTED":disposition=="CLARIFY"?"CLARIFICATION_REQUIRED":disposition=="BLOCK"?"NOT_APPLICABLE":"UNSUPPORTED",["disposition"]=disposition,["reason"]=reason,["requestedAnswerFamily"]=family,["subjectId"]=null,["direction"]="NOT_APPLICABLE",["ruleId"]="compositional-"+Lower(reason)};
        if(Str(safe,"classification")=="BLOCK")d=Candidate("BLOCK","READ_ONLY_QUESTIONS_ONLY","NOT_APPLICABLE");
        else if(Str(safe,"classification")=="UNCERTAIN")d=Candidate("CLARIFY","SAFETY_CONTEXT_UNRESOLVED");
        else
        {
            c=Compose(q,p);layers.AddRange(new[]{"wps.smith.semantic-policy/1.3.0","wps.smith.semantic-policy/1.2.0","wps.smith.semantic-policy/1.1.0"});var previous=LanguageUsability.Evaluate(q,ids);
            if(c.reason is not null)d=Candidate(c.reason is "VISIBLE_COUNT_UNSUPPORTED" or "UNSUPPORTED_VERDICT"?"UNSUPPORTED":"CLARIFY",c.reason,c.family??"UNRESOLVED",c.reason=="UNSUPPORTED_VERDICT"?"EVIDENCE_INVESTIGATION":"APPROVED_DERIVED_VIEW");
            else if(c.family==SchemaSemanticAwareness.Family)
            {
                d=Candidate("ADMIT","SCHEMA_DEFINITION_LOOKUP",SchemaSemanticAwareness.Family,"APPROVED_SCHEMA_CONTEXT");var known=SchemaSemanticAwareness.Evaluate(c.canonical!,ids);if((string)known["requestedAnswerFamily"]! == SchemaSemanticAwareness.Family&&(string)known["disposition"]! == "CLARIFY"){d["disposition"]="CLARIFY";d["reason"]=known["reason"];d["contractCompatibility"]="CLARIFICATION_REQUIRED";}
            }
            else if(c.family is not null)d=Candidate("ADMIT","ADMITTED",c.family);
            else
            {
                var original=SemanticIntentAdmission.Evaluate(q,ids);var normalized=SemanticIntentAdmission.Evaluate(c.form!,ids);
                if((string)original["disposition"]! == "ADMIT"){d=original;c.route="HISTORICAL_ORIGINAL_ADMISSION";}
                else if(new[]{"RECORDED_FIELDS","RECORDED_CONNECTIONS","RECORDED_PROVENANCE","RECORDED_REVIEW_PRIORITY"}.Contains((string)normalized["requestedAnswerFamily"]!)&&new[]{"ADMIT","CLARIFY"}.Contains((string)normalized["disposition"]!))
                {
                    d=Candidate("CLARIFY",(string)normalized["disposition"]! == "ADMIT"?"BACKEND_ORIGINAL_FORM_REQUIRED":(string)normalized["reason"]!,(string)normalized["requestedAnswerFamily"]!,"EVIDENCE_INVESTIGATION");foreach(string key in new[]{"referenceStatus","subjectId","direction"})d[key]=normalized[key];c.canonical=c.form;c.route="BACKEND_GUIDANCE_ONLY";
                }
                else if((string)previous["disposition"]! == "BLOCK"){d=Candidate("CLARIFY","SAFETY_CONTEXT_UNRESOLVED");c.route="LEGACY_BLOCK_REQUIRES_REVIEW";}
                else{d=previous;c.route="HISTORICAL_FALLBACK";}
            }
        }
        var routing=new{contractVersion=Str(p,"routingVersion"),activeCandidate=new{version=Str(p,"version"),sha256=PolicySha},evaluatedPolicyLayers=layers,layerOrder="NESTED_CALL_CHAIN_NOT_COMPLETION_ORDER",finalDecisionPolicy=new{version=(string)d["policyVersion"]!,sha256=(string)d["policySha256"]!},originalQuestionSha256=SemanticIntentAdmission.QuestionHash(q),canonicalFormSha256=c.canonical is null?null:SemanticIntentAdmission.QuestionHash(c.canonical),recognitionRoute=c.route,finalDisposition=(string)d["disposition"]!,fallbackReason=c.route=="HISTORICAL_FALLBACK"?(string)d["reason"]!:null,safetyAssessment=safe};return J(new{decision=d,routing,normalization=c});
    }
    internal static string? Guidance(JsonElement assessment)
    {
        var p=Load();var d=assessment.GetProperty("decision");if(Str(d,"reason")=="SUBJECT_NOT_AUTHENTICATED_BY_QUESTION_AND_INDEX")return "The requested entity ID could not be authenticated against the active dataset. Select an existing node in the graph or provide a valid recorded entity ID.";if(!p.GetProperty("guidance").TryGetProperty(Str(d,"reason"),out var value))return null;string text=value.GetString()!;var form=assessment.GetProperty("normalization");if(Str(form,"route")=="BACKEND_GUIDANCE_ONLY"&&form.GetProperty("canonical").ValueKind==JsonValueKind.String)text+=" Suggested formulation: "+Str(form,"canonical")+".";return text;
    }
    internal static JsonElement Binding(string q,JsonElement a,SchemaDefinitionCapture f,JsonElement? view=null)
    {
        SemanticIntentAdmission.Need(Hash(a)==Hash(Assess(q,f.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!)))&&f.Snapshot.GetProperty("revision").GetInt64()>=0&&f.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()).Distinct().Count()==f.Graph.GetProperty("nodes").GetArrayLength());var boundIds=f.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).ToHashSet();SemanticIntentAdmission.Need(!string.IsNullOrEmpty(Str(f.Snapshot,"corpus_id"))&&!string.IsNullOrEmpty(Str(f.Snapshot,"snapshot_id"))&&f.Graph.GetProperty("edges").EnumerateArray().All(e=>boundIds.Contains(Str(e,"source"))&&boundIds.Contains(Str(e,"target"))&&e.GetProperty("type").ValueKind==JsonValueKind.String));SemanticIntentAdmission.Need(f.Graph.GetProperty("snapshotSha256").GetString()==Str(f.Snapshot,"snapshot_sha256")&&Regex.IsMatch(Str(f.Snapshot,"snapshot_sha256"),"\\A[a-f0-9]{64}\\z"));return J(new{contractVersion=Str(Load(),"bindingVersion"),questionSha256=SemanticIntentAdmission.QuestionHash(q),semanticIntentSha256=Hash(a.GetProperty("decision")),policySha256=PolicySha,routingSha256=Hash(a.GetProperty("routing")),canonicalFormSha256=a.GetProperty("routing").GetProperty("canonicalFormSha256"),snapshot=f.Snapshot,viewContextSha256=view.HasValue?Hash(view.Value):null,captureSha256=Hash(J(new{schemaIdentity=f.SchemaIdentity,snapshot=f.Snapshot,graph=f.Graph}))});
    }
    internal static JsonElement ResolveSchema(string q,SchemaDefinitionCapture f,JsonElement intent)
    {
        var a=Assess(q,f.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!));SemanticIntentAdmission.Need(Hash(a.GetProperty("decision"))==Hash(intent)&&Str(intent,"requestedAnswerFamily")==SchemaSemanticAwareness.Family&&Str(intent,"disposition") is "ADMIT" or "CLARIFY");string canonical=Str(a.GetProperty("normalization"),"canonical");var catalog=Read("EvidenceSchemaSemanticCatalog",SchemaSemanticAwareness.CatalogSha);var basePolicy=Read("SmithSchemaSemanticPolicy",SchemaSemanticAwareness.PolicySha);var m=basePolicy.GetProperty("grammar").EnumerateArray().Select(g=>Regex.Match(Normalize(canonical),"\\A(?:"+g.GetString()+")\\z")).First(x=>x.Success);string term=m.Groups[2].Value.Trim('"','\'','“','”','‘','’'),owner=m.Groups[3].Value.Trim('"','\'','“','”','‘','’');string kind=basePolicy.GetProperty("kinds").TryGetProperty(m.Groups[1].Value,out var k)?k.GetString()!:"ANY";
        var found=catalog.GetProperty("definitions").EnumerateArray().Where(d=>(kind=="ANY"||Str(d,"kind")==kind)&&(owner==""||Lower(d.GetProperty("owner").GetString()??"")==owner)&&(Lower(Str(d,"canonicalTerm"))==term||d.GetProperty("aliases").EnumerateArray().Any(x=>Lower(x.GetString()!)==term))).ToArray();Dictionary<string,object?> result;
        if(f.SchemaIdentity!=SchemaSemanticAwareness.SchemaId||found.Length==0)
        {
            bool compatible=f.SchemaIdentity==SchemaSemanticAwareness.SchemaId;result=new(){["state"]="SCHEMA_EXPLANATION",["resolutionStatus"]="UNAVAILABLE",["reason"]=compatible?"UNREGISTERED_SCHEMA_TERM":"UNSUPPORTED_EVIDENCE_SCHEMA",["text"]=compatible?"No verified semantic definition is registered for this term in the applicable schema catalog.":"No verified schema definition is available for this unsupported evidence-schema identity/version.",["definition"]=null,["definedBySchema"]=false,["presentInCapturedGraph"]=null,["promote"]=false};
            if(compatible)
            {
                bool Eq(string v)=>Lower(v)==term;var nodes=f.Graph.GetProperty("nodes").EnumerateArray();bool present=((kind is "ANY" or "NODE_LABEL")&&nodes.Any(n=>n.GetProperty("labels").EnumerateArray().Any(x=>Eq(x.GetString()!))))||((kind is "ANY" or "RELATIONSHIP_TYPE")&&f.Graph.GetProperty("edges").EnumerateArray().Any(e=>Eq(Str(e,"type"))));
                if(owner!=""&&(kind is "ANY" or "PROPERTY"))present=present||nodes.Any(n=>n.GetProperty("labels").EnumerateArray().Any(l=>Lower(l.GetString()!)==owner)&&n.GetProperty("props").EnumerateObject().Any(x=>Eq(x.Name)));result["presentInCapturedGraph"]=kind=="ENUM_VALUE"?null:(object)present;if(present)result["text"]="The term is structurally present in the captured admitted graph, but no verified semantic definition is registered for it in the applicable schema catalog.";
            }
        }
        else
        {
            var previous=LanguageUsability.ResolveSchema(canonical,f,J(LanguageUsability.Evaluate(canonical,f.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!))));result=previous.EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)x.Value);result.Remove("schemaBinding");result.Remove("schemaBindingSha256");
        }
        var binding=Binding(q,a,f);result["semanticIntent"]=a.GetProperty("decision");result["languageRouting"]=a.GetProperty("routing");result["compositionalBinding"]=binding;result["compositionalBindingSha256"]=Hash(binding);return J(result);
    }
    internal static JsonElement ResolveGraph(string q,GraphContextCapture capture,JsonElement intent)
    {
        var a=Assess(q,capture.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!));SemanticIntentAdmission.Need(Hash(a.GetProperty("decision"))==Hash(intent)&&Str(intent,"disposition")=="ADMIT");string? canonical=a.GetProperty("normalization").GetProperty("canonical").GetString();if(canonical is null){var legacy=GraphContextResolver.Resolve(q,capture,intent);var diagnostic=legacy.EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)x.Value);diagnostic["languageRouting"]=a.GetProperty("routing");return J(diagnostic);}
        var original=GraphContextResolver.Resolve(canonical,capture,J(SemanticIntentAdmission.Evaluate(canonical,capture.Graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!))));if(Str(original,"state")!="DERIVED_VIEW_ANSWER")return original;var result=original.EnumerateObject().ToDictionary(x=>x.Name,x=>(object?)x.Value);result.Remove("semanticViewBinding");JsonElement? view=Str(intent,"requestedAnswerFamily")=="GRAPH_PRIORITIES"?J(new{viewIdentity=capture.ViewIdentity,visibleIds=capture.VisibleIds,priorities=capture.Priorities.Select(x=>new{id=x.Id,review=x.Review,conflict=x.Conflict})}):null;var binding=Binding(q,a,new(SchemaSemanticAwareness.SchemaId,capture.Snapshot,capture.Graph),view);result["semanticIntent"]=intent;result["languageRouting"]=a.GetProperty("routing");result["compositionalBinding"]=binding;result["compositionalBindingSha256"]=Hash(binding);return J(result);
    }
}
