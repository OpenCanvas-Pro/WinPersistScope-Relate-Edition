namespace Desktop.Domain;
public sealed record ExperimentState(string Message)
{
    public static ExperimentState Synthetic() => new("Synthetic evidence only — no scanner executed.");
}
