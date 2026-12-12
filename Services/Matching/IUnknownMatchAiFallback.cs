namespace Erinnerfant.Services.Matching;

/// <summary>
/// Optional, later AI layer of the matching (issue #35). It is asked only when deterministic matching ended in
/// <see cref="MatchOutcome.Unknown"/> and may rephrase the input into one of the candidate answers; the deterministic
/// matcher still makes the decision. The default implementation does nothing, so unknown inputs stay discarded.
/// </summary>
public interface IUnknownMatchAiFallback
{
    /// <summary>Rephrases an unknown input, or returns <c>null</c> to leave it unknown.</summary>
    /// <param name="context">The unknown input with its question and candidate answers.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> TryRephraseAsync(UnknownMatchContext context, CancellationToken cancellationToken = default);
}

/// <summary>An input the deterministic matching could not decide.</summary>
/// <param name="Input">The raw input.</param>
/// <param name="NormalizedInput">The normalized input.</param>
/// <param name="Question">The question, if known.</param>
/// <param name="Candidates">The answers the input may stand for.</param>
public sealed record UnknownMatchContext(string Input, string NormalizedInput, string? Question, IReadOnlyList<string> Candidates);

/// <summary>The default <see cref="IUnknownMatchAiFallback"/>: no AI, unknown inputs stay unknown and are discarded.</summary>
public sealed class NoOpUnknownMatchAiFallback : IUnknownMatchAiFallback
{
    /// <inheritdoc />
    public Task<string?> TryRephraseAsync(UnknownMatchContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(null);
}
