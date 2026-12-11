namespace Erinnerfant.Services.Proactive;

/// <summary>Outcome of one run of the periodic worker.</summary>
/// <param name="Outcome">Why the run ended the way it did.</param>
/// <param name="DeliveredCount">The number of newly delivered cards.</param>
public sealed record ProactiveRunResult(ProactiveRunOutcome Outcome, int DeliveredCount = 0)
{
    /// <summary>Gets the result of a run skipped because another run was in progress.</summary>
    public static ProactiveRunResult AlreadyRunning { get; } = new(ProactiveRunOutcome.AlreadyRunning);
}
