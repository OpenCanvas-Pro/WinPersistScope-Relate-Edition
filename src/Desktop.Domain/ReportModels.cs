using System.Collections.ObjectModel;
namespace Desktop.Domain;

// Limits are Desktop G0 hypotheses, not limits guaranteed by the scanner.
public sealed record ReportLimits(int MaxBytes = 50 * 1024 * 1024, int MaxDepth = 32,
    int MaxNodes = 500_000, int MaxRows = 30_000, int MaxText = 262_144)
{
    internal bool IsValid => MaxBytes is > 0 and <= 50 * 1024 * 1024 &&
        MaxDepth is > 0 and <= 32 && MaxNodes is > 0 and <= 500_000 &&
        MaxRows is > 0 and <= 30_000 && MaxText is > 0 and <= 262_144;
}
public sealed record ReportError(string Code, string? Field = null);
public sealed record Finding(string SourceType, string Name, string Location, string Command,
    string TargetPath, bool? TargetExists, string TargetCheck, string ArtifactKind,
    string SignatureStatus, string? Publisher, string? SHA256, string HashStatus,
    string ReviewLevel, ReadOnlyCollection<string> Reasons, string? CommandResolution,
    string? SignatureInspectionHint);
public sealed record TaskAction(string Type, string? Execute, string? Arguments,
    string? WorkingDirectory, string? ClassId);
public sealed record TaskRecord(string TaskPath, string TaskName, string State,
    int TriggerCount, ReadOnlyCollection<TaskAction> Actions);
public sealed record CollectionError(string Source, string Category, string Message);
public sealed record ValidatedReport(DateTimeOffset ScanUtc, ReadOnlyCollection<string> Scope,
    ReadOnlyCollection<Finding> Findings, ReadOnlyCollection<TaskRecord> ScheduledTasks,
    ReadOnlyCollection<CollectionError> CollectionErrors, string TaskCollectionStatus,
    bool HasGaps, ReadOnlyCollection<string> Notices)
{
    // Validation is not authorship, host identity, execution, cleanliness or a malware verdict.
    public string MalwareVerdict => "NotAssessed";
    public string EffectiveExecution => "NotEstablished";
}
public sealed record ReportLoadResult(ValidatedReport? Report, string? Sha256, ReportError? Error)
{
    public bool Success => Report is not null && Error is null;
    public static ReportLoadResult Fail(string code, string? field = null) => new(null, null, new(code, field));
}
public sealed class ReportSession
{
    public ReportLoadResult? Current { get; private set; }
    public ReportLoadResult Import(ReadOnlyMemory<byte> bytes, ReportLimits? limits = null)
    {
        var result = new ReportValidator(limits).LoadFromBytes(bytes);
        if (result.Success) Current = result;
        return result;
    }
}
// Presentation adapters must use text controls only, never XAML/HTML/URI interpretation.
public static class ReportPresentation
{
    public static string ErrorText(ReportError error) => error.Code;
}
