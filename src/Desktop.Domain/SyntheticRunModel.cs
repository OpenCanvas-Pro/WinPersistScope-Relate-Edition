namespace Desktop.Domain;

// Pure transition specification; no OS calls, process ownership or containment claims.
public enum RunPhase { Idle, Preparing, Running, Validating, CancelRequested, Completed, CompletedWithGaps, Failed, Cancelled, TimedOut }
public enum RunEvent { Start, Admitted, AdmissionFailed, ProcessZero, ProcessNonzero, Valid, ValidWithGaps, Invalid, Cancel, Timeout, ConfirmStopped, TerminationUnconfirmed }
public sealed record SyntheticRunModel(RunPhase Phase=RunPhase.Idle, bool RestartBlocked=false,
    bool TimeoutRequested=false, string? Error=null)
{
    public SyntheticRunModel Apply(RunEvent e)
    {
        if (RestartBlocked)
            return e==RunEvent.ConfirmStopped ? this with {RestartBlocked=false} : this;
        if (e==RunEvent.Start && Phase==RunPhase.Idle) return new(RunPhase.Preparing);
        bool active=Phase is RunPhase.Preparing or RunPhase.Running or RunPhase.Validating;
        if (active && e is RunEvent.Cancel or RunEvent.Timeout)
            return new(RunPhase.CancelRequested,TimeoutRequested:e==RunEvent.Timeout);
        if (Phase==RunPhase.CancelRequested)
            return e switch {
                RunEvent.ConfirmStopped=>new(TimeoutRequested?RunPhase.TimedOut:RunPhase.Cancelled),
                RunEvent.TerminationUnconfirmed=>new(RunPhase.Failed,true,TimeoutRequested,"termination_unconfirmed"),
                _=>this
            };
        return (Phase,e) switch {
            (RunPhase.Preparing,RunEvent.Admitted)=>new(RunPhase.Running),
            (RunPhase.Preparing,RunEvent.AdmissionFailed)=>new(RunPhase.Failed,Error:"admission_failed"),
            (RunPhase.Running,RunEvent.ProcessZero)=>new(RunPhase.Validating),
            (RunPhase.Running,RunEvent.ProcessNonzero)=>new(RunPhase.Failed,Error:"exit_nonzero"),
            (RunPhase.Validating,RunEvent.Valid)=>new(RunPhase.Completed),
            (RunPhase.Validating,RunEvent.ValidWithGaps)=>new(RunPhase.CompletedWithGaps),
            (RunPhase.Validating,RunEvent.Invalid)=>new(RunPhase.Failed,Error:"invalid_report"),
            _=>this
        };
    }
}
