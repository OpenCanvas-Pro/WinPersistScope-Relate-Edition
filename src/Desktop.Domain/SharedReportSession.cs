namespace Desktop.Domain;

// One validated publication for all views. Bytes are privately owned; failed imports
// cannot replace Current or advance Revision. This is not a physical-file reader.
public sealed class SharedReportSession
{
    private byte[] bytes=[];
    public ReportLoadResult? Current {get;private set;}
    public long Revision {get;private set;}
    public byte[] CopyCurrentBytes()=>bytes.ToArray();
    public ReportLoadResult Import(ReadOnlyMemory<byte> input,ReportLimits? limits=null)
    {
        limits ??= new();
        if(!limits.IsValid) return ReportLoadResult.Fail("err.rep.limits");
        if(input.Length>limits.MaxBytes)
            return ReportLoadResult.Fail("err.rep.size");
        var owned=input.ToArray();
        var result=new ReportValidator(limits).LoadFromBytes(owned);
        if(result.Success){bytes=owned;Current=result;Revision++;}
        return result;
    }
}
