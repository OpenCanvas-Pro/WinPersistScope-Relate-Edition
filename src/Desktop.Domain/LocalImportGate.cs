using System.Text.RegularExpressions;
namespace Desktop.Domain;

// No filesystem probing: native handle/ancestor/race safety has not been qualified.
// Never pass a report's TargetPath or Command here as an instruction.
public static class LocalImportGate
{
    public static ReportLoadResult Load(string? path)
    {
        if (path is null || !Regex.IsMatch(path, @"\A[A-Za-z]:\\[^:*?""<>|\x00-\x1f]+\z") ||
            path.Split('\\').Skip(1).Any(p=>p is "" or "." or ".." || p.EndsWith(' ') || p.EndsWith('.')))
            return ReportLoadResult.Fail("err.rep.path");
        return ReportLoadResult.Fail("err.rep.file_import_not_qualified");
    }
}
