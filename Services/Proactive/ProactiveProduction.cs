namespace Erinnerfant.Services.Proactive;

/// <summary>The result of a producer in one run of the periodic worker.</summary>
/// <param name="Candidates">The cards to deliver, most wanted first; the worker delivers as many as the budget allows.</param>
/// <param name="CurrentSourceKeys">
/// The source keys of everything still due, delivered or not; open cards of the producer's type with other keys are
/// retired, e.g. a reminder whose contact was called meanwhile.
/// </param>
public sealed record ProactiveProduction(IReadOnlyList<ProactiveCandidate> Candidates, IReadOnlyCollection<string> CurrentSourceKeys)
{
    /// <summary>Gets a production with nothing due.</summary>
    public static ProactiveProduction Empty { get; } = new([], []);
}
