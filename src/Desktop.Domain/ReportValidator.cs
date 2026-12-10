using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Desktop.Domain;

public sealed class ReportValidator
{
    private readonly ReportLimits limits;
    private sealed class Rejected(string code, string? field = null) : Exception
    { public string Code { get; } = code; public string? Field { get; } = field; }
    public ReportValidator(ReportLimits? limits = null) => this.limits = limits ?? new();

    public ReportLoadResult LoadFromBytes(ReadOnlyMemory<byte> input)
    {
        if (!limits.IsValid) return ReportLoadResult.Fail("err.rep.limits");
        if (input.Length > limits.MaxBytes) return ReportLoadResult.Fail("err.rep.size");
        // Own the bounded bytes: hash and validation refer to the same snapshot.
        var bytes = input.ToArray();
        try
        {
            ReadOnlySpan<byte> data = bytes;
            if (data.StartsWith(new byte[] { 0xef, 0xbb, 0xbf })) data = data[3..];
            _ = new UTF8Encoding(false, true).GetCharCount(data);
            CheckTokens(data);
            using var doc = JsonDocument.Parse(data.ToArray(), new JsonDocumentOptions { MaxDepth = limits.MaxDepth });
            var report = Validate(doc.RootElement);
            return new(report, Convert.ToHexString(SHA256.HashData(bytes)), null);
        }
        catch (Rejected ex) { return ReportLoadResult.Fail(ex.Code, ex.Field); }
        catch (DecoderFallbackException) { return ReportLoadResult.Fail("err.rep.encoding"); }
        catch (JsonException) { return ReportLoadResult.Fail("err.rep.json"); }
        catch (InvalidOperationException) { return ReportLoadResult.Fail("err.rep.json"); }
        // Unexpected programming/resource failures are not silently converted into successful validation.
    }
    private void CheckTokens(ReadOnlySpan<byte> data)
    {
        // Parse with one extra level so a depth overflow receives a stable limit code.
        var reader = new Utf8JsonReader(data, new JsonReaderOptions { MaxDepth = limits.MaxDepth + 1 });
        var objects = new Stack<HashSet<string>>();
        int nodes = 0;
        while (reader.Read())
        {
            if (++nodes > limits.MaxNodes) throw new Rejected("err.rep.nodes");
            if (reader.TokenType is JsonTokenType.StartArray or JsonTokenType.StartObject &&
                reader.CurrentDepth + 1 > limits.MaxDepth) throw new Rejected("err.rep.depth");
            if (reader.TokenType == JsonTokenType.StartObject) objects.Push(new(StringComparer.Ordinal));
            if (reader.TokenType == JsonTokenType.EndObject) objects.Pop();
            if (reader.TokenType is JsonTokenType.String or JsonTokenType.PropertyName)
            {
                var text = reader.GetString()!;
                if (text.Length > limits.MaxText) throw new Rejected("err.rep.text");
                if (reader.TokenType == JsonTokenType.PropertyName && !objects.Peek().Add(text))
                    throw new Rejected("err.rep.duplicate_field");
            }
        }
    }
    private static void Require(bool condition, string code, string? field = null)
    { if (!condition) throw new Rejected(code, field); }
    private static JsonElement Prop(JsonElement obj, string key)
    {
        Require(obj.ValueKind == JsonValueKind.Object, "err.rep.type");
        Require(obj.TryGetProperty(key, out var value), "err.rep.required", key);
        return value;
    }
    private static void Fields(JsonElement obj, string required, string optional = "")
    {
        Require(obj.ValueKind == JsonValueKind.Object, "err.rep.type");
        var requiredNames = required.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var allowed = requiredNames.Concat(optional.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet(StringComparer.Ordinal);
        foreach (var prop in obj.EnumerateObject())
            Require(allowed.Contains(prop.Name), "err.rep.extra_field"); // Never echo attacker-controlled keys.
        foreach (var key in requiredNames) _ = Prop(obj, key);
    }
    private static string S(JsonElement obj, string key)
    {
        var e = Prop(obj, key); Require(e.ValueKind == JsonValueKind.String, "err.rep.type", key);
        return e.GetString()!;
    }
    private static string? NS(JsonElement obj, string key) => Prop(obj, key).ValueKind == JsonValueKind.Null ? null : S(obj, key);
    private static int N(JsonElement obj, string key)
    {
        var e = Prop(obj, key); Require(e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out _), "err.rep.type", key);
        var n = e.GetInt32(); Require(n >= 0, "err.rep.count", key); return n;
    }
    private static bool B(JsonElement obj, string key)
    {
        var e = Prop(obj, key); Require(e.ValueKind is JsonValueKind.True or JsonValueKind.False, "err.rep.type", key);
        return e.GetBoolean();
    }
    private static bool? NB(JsonElement obj, string key) => Prop(obj, key).ValueKind == JsonValueKind.Null ? null : B(obj, key);
    private static JsonElement[] A(JsonElement obj, string key)
    {
        var e = Prop(obj, key); Require(e.ValueKind == JsonValueKind.Array, "err.rep.type", key);
        return e.EnumerateArray().ToArray();
    }
    private static string[] Strings(JsonElement obj, string key) => A(obj, key).Select(e => {
        Require(e.ValueKind == JsonValueKind.String, "err.rep.type", key); return e.GetString()!;
    }).ToArray();
    private static string E(JsonElement obj, string key, string values)
    {
        var s = S(obj, key); Require(values.Split(' ').Contains(s, StringComparer.Ordinal), "err.rep.enum", key); return s;
    }
    private static void Count(JsonElement obj, string key, int actual) =>
        Require(N(obj, key) == actual, "err.rep.count_mismatch", key);

    private ValidatedReport Validate(JsonElement root)
    {
        Fields(root, "SchemaVersion Tool ScanUtc Scope Summary Findings CollectionErrors ScheduledTasks");
        Require(S(root,"SchemaVersion") == "0.1.2", "err.rep.schema");
        Require(S(root,"Tool") == "WinPersistScope", "err.rep.tool");
        var date = S(root,"ScanUtc");
        Require(Regex.IsMatch(date, @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$", RegexOptions.CultureInvariant),
            "err.rep.timestamp", "ScanUtc");
        Require(DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var instant), "err.rep.timestamp", "ScanUtc");
        var scope = Strings(root,"Scope");
        const string sources = "UserStartup CommonStartup RegistryRun RegistryRunOnce";
        Require(scope.Distinct(StringComparer.Ordinal).Count() == scope.Length &&
            scope.All(s => (sources + " ScheduledTasks").Split(' ').Contains(s, StringComparer.Ordinal)), "err.rep.scope");
        // Observed scanner always declares these four sources.
        Require(sources.Split(' ').All(scope.Contains), "err.rep.scope");
        var rawFindings = A(root,"Findings"); var rawTasks = A(root,"ScheduledTasks"); var rawErrors = A(root,"CollectionErrors");
        Require((long)rawFindings.Length + rawTasks.Length + rawErrors.Length <= limits.MaxRows, "err.rep.rows");
        var notices = new List<string>();
        var findings = rawFindings.Select(f => {
            Fields(f,"SourceType Location Name Command TargetPath TargetCheck TargetExists ArtifactKind SignatureStatus SignatureInspectionHint Publisher SHA256 HashStatus ReviewLevel Reasons","CommandResolution");
            var src = E(f,"SourceType",sources);
            var resolution = f.TryGetProperty("CommandResolution",out _) ?
                E(f,"CommandResolution","NotApplicable Unresolved Empty UnresolvedEnvironment NonLocalOrUnresolved IndirectHost DirectLocalCandidate") : null;
            if (resolution is null) notices.Add("CommandResolutionAbsent");
            var sha = NS(f,"SHA256");
            Require(sha is null || Regex.IsMatch(sha,@"\A[0-9A-Fa-f]{64}\z"),"err.rep.hash");
            var hashStatus = E(f,"HashStatus","Computed NotChecked NotRequested Unavailable NotApplicable");
            Require((hashStatus == "Computed") == (sha is not null), "err.rep.consistency", "HashStatus");
            return new Finding(src,S(f,"Name"),S(f,"Location"),S(f,"Command"),S(f,"TargetPath"),NB(f,"TargetExists"),
                E(f,"TargetCheck","Attempted SkippedNonLocalOrUnresolved NotApplicable"),
                E(f,"ArtifactKind","LaunchCandidate FolderMetadata"),
                S(f,"SignatureStatus"),NS(f,"Publisher"),sha,hashStatus,
                E(f,"ReviewLevel","Review Informational"),Array.AsReadOnly(Strings(f,"Reasons")),
                resolution,NS(f,"SignatureInspectionHint"));
        }).ToArray();
        var tasks = rawTasks.Select(t => {
            Fields(t,"SourceType TaskPath TaskName State ActionCount Actions TriggerCount CollectionState");
            Require(S(t,"SourceType") == "ScheduledTasks" && S(t,"CollectionState") == "DefinitionCollected","err.rep.enum");
            Require(!string.IsNullOrWhiteSpace(S(t,"TaskName")),"err.rep.task_name");
            var actions=A(t,"Actions").Select(a => {
                Fields(a,"Type Execute Arguments WorkingDirectory ClassId");
                return new TaskAction(S(a,"Type"),NS(a,"Execute"),NS(a,"Arguments"),NS(a,"WorkingDirectory"),NS(a,"ClassId"));
            }).ToArray();
            Count(t,"ActionCount",actions.Length);
            return new TaskRecord(S(t,"TaskPath"),S(t,"TaskName"),S(t,"State"),N(t,"TriggerCount"),Array.AsReadOnly(actions));
        }).ToArray();
        var errors = rawErrors.Select(e => {
            Fields(e,"Source Category Message"); return new CollectionError(S(e,"Source"),S(e,"Category"),S(e,"Message"));
        }).ToArray();
        var sum=Prop(root,"Summary");
        Fields(sum,"Findings NeedsReview CollectionErrors Inspection ScheduledTaskCollection","RegistryCommands RegistryDirectCandidates RegistryCommandsUnresolved");
        Count(sum,"Findings",findings.Length); Count(sum,"NeedsReview",findings.Count(f=>f.ReviewLevel=="Review")); Count(sum,"CollectionErrors",errors.Length);
        foreach(var f in findings)
        {
            Require((f.Reasons.Count>0)==(f.ReviewLevel=="Review"),"err.rep.consistency","ReviewLevel");
            if(f.TargetCheck!="Attempted") Require(f.TargetExists is null,"err.rep.consistency","TargetExists");
            Require(f.HashStatus!="Computed" || f.TargetExists==true && f.ArtifactKind=="LaunchCandidate","err.rep.consistency","HashStatus");
            Require((f.ArtifactKind=="FolderMetadata") == (f.TargetCheck=="NotApplicable"),"err.rep.consistency","ArtifactKind");
            if(f.ArtifactKind=="FolderMetadata")
                Require(f.SourceType is "UserStartup" or "CommonStartup" && f.TargetCheck=="NotApplicable" && f.SignatureStatus=="NotApplicable" && f.HashStatus=="NotApplicable","err.rep.consistency","ArtifactKind");
        }
        var registry=findings.Where(f=>f.SourceType is "RegistryRun" or "RegistryRunOnce").ToArray();
        string[] rc={"RegistryCommands","RegistryDirectCandidates","RegistryCommandsUnresolved"};
        var present=rc.Count(k=>sum.TryGetProperty(k,out _));
        Require(present is 0 or 3,"err.rep.registry_counts");
        if(present==3)
        {
            Require(registry.All(f=>f.CommandResolution is not null),"err.rep.registry_context");
            var direct=registry.Count(f=>f.CommandResolution=="DirectLocalCandidate");
            Count(sum,rc[0],registry.Length);Count(sum,rc[1],direct);Count(sum,rc[2],registry.Length-direct);
        } else notices.Add("RegistryCountsAbsent");
        var inspection=Prop(sum,"Inspection");
        Fields(inspection,"ArtifactsCollected LaunchCandidates FolderMetadata TargetFilesFound SignatureStatusCounts SignatureInspectionCompleted HashingRequested HashesComputed");
        var launch=findings.Where(f=>f.ArtifactKind=="LaunchCandidate").ToArray();
        Count(inspection,"ArtifactsCollected",findings.Length);Count(inspection,"LaunchCandidates",launch.Length);
        Count(inspection,"FolderMetadata",findings.Count(f=>f.ArtifactKind=="FolderMetadata"));
        Count(inspection,"TargetFilesFound",launch.Count(f=>f.TargetExists==true));
        var hashRequested=B(inspection,"HashingRequested");
        Require(findings.All(f=>f.HashStatus=="NotApplicable" || (hashRequested ? f.HashStatus!="NotRequested" : f.HashStatus=="NotRequested")),"err.rep.consistency","HashingRequested");
        Count(inspection,"HashesComputed",launch.Count(f=>f.SHA256 is not null));
        string[] sig={"Valid","NotSigned","Unavailable","NotChecked","NotApplicable"};
        var counts=Prop(inspection,"SignatureStatusCounts");
        Fields(counts,"Valid NotSigned Unavailable NotChecked NotApplicable Other");
        foreach(var status in sig) Count(counts,status,findings.Count(f=>f.SignatureStatus==status));
        Count(counts,"Other",findings.Count(f=>!sig.Contains(f.SignatureStatus)));
        Count(inspection,"SignatureInspectionCompleted",launch.Count(f=>f.SignatureStatus is not ("Unavailable" or "NotChecked" or "NotApplicable")));
        // Raw native signature status, task state and action type are open strings in Core.
        if(findings.Any(f=>!sig.Contains(f.SignatureStatus)))notices.Add("UnrecognizedOrOtherSignatureStatus");
        var taskSummary=Prop(sum,"ScheduledTaskCollection");
        Fields(taskSummary,"Requested Status Source SourceItemsSeen Collected ErrorCount Limitations");
        var requested=B(taskSummary,"Requested");
        var statusTask=E(taskSummary,"Status","NotRequested Completed Partial Failed");
        Require(S(taskSummary,"Source")=="Get-ScheduledTask","err.rep.enum","Source");
        _=Strings(taskSummary,"Limitations");
        Count(taskSummary,"Collected",tasks.Length);
        var seen=N(taskSummary,"SourceItemsSeen");var taskErrors=N(taskSummary,"ErrorCount");
        Require(seen>=tasks.Length && taskErrors<=errors.Length,"err.rep.count_mismatch","ScheduledTaskCollection");
        Require(requested==scope.Contains("ScheduledTasks"),"err.rep.consistency","Requested");
        if(!requested)Require(statusTask=="NotRequested" && tasks.Length==0 && seen==0 && taskErrors==0,"err.rep.consistency","ScheduledTaskCollection");
        else {
            Require(statusTask!="NotRequested","err.rep.consistency","Status");
            Require(statusTask=="Completed" ? taskErrors==0 : taskErrors>0,"err.rep.consistency","ErrorCount");
            if(statusTask=="Failed")Require(tasks.Length==0,"err.rep.consistency","Collected");
        }
        if(tasks.Select(t=>(t.TaskPath,t.TaskName)).Distinct().Count()!=tasks.Length)notices.Add("DuplicateTaskIdentityNotComparable");
        if(instant.Offset!=TimeSpan.Zero)notices.Add("TimestampHasExplicitNonUtcOffset");
        var gaps=errors.Length>0 || statusTask is "Partial" or "Failed" ||
            findings.Any(f=>f.TargetExists is null && f.ArtifactKind=="LaunchCandidate" ||
                f.SignatureStatus=="Unavailable" || !sig.Contains(f.SignatureStatus) || f.HashStatus=="Unavailable");
        return new(instant,Array.AsReadOnly(scope),Array.AsReadOnly(findings),Array.AsReadOnly(tasks),
            Array.AsReadOnly(errors),statusTask,gaps,Array.AsReadOnly(notices.Distinct().ToArray()));
    }
}
