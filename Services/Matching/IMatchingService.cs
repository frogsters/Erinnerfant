namespace Erinnerfant.Services.Matching;

/// <summary>
/// The central answer matching of every quiz and app feature (issue #35): normalizes typed or spoken German input,
/// matches it against accepted answers with number and umlaut tolerance, recognizes negations and lets the last clear
/// signal word decide contradictory input. Inputs that cannot be matched are <see cref="MatchOutcome.Unknown"/>; they
/// are not stored but discarded and count as wrong. Only then an optional <see cref="IUnknownMatchAiFallback"/> is asked.
/// </summary>
public interface IMatchingService
{
    /// <summary>Lower-cases the input, expands common abbreviations and removes punctuation; umlauts are kept.</summary>
    string Normalize(string? input);

    /// <summary>Gets the yes/no of an utterance from its last clear signal word.</summary>
    AnswerPolarity DetectPolarity(string? input);

    /// <summary>Gets the numbers named in an utterance, digits and German number words alike, without negated ones.</summary>
    IReadOnlyList<int> ExtractNumbers(string? input);

    /// <summary>Matches an answer deterministically, without the AI fallback.</summary>
    MatchResult Evaluate(string? input, AnswerKey key);

    /// <summary>Matches an answer; only an unknown result is handed to the AI fallback.</summary>
    Task<MatchResult> MatchAsync(string? input, AnswerKey key, CancellationToken cancellationToken = default);

    /// <summary>Matches an answer naming several items deterministically.</summary>
    /// <param name="input">The input.</param>
    /// <param name="expected">The items to name.</param>
    /// <param name="others">Known other items, so a wrong item is not unknown.</param>
    /// <param name="order">How numbers are compared.</param>
    ListMatchResult EvaluateItems(string? input, IReadOnlyList<AnswerKey> expected, IReadOnlyList<AnswerKey> others, ItemOrder order);

    /// <summary>Matches an answer naming several items; only an unknown result is handed to the AI fallback.</summary>
    Task<ListMatchResult> MatchItemsAsync(string? input, IReadOnlyList<AnswerKey> expected, IReadOnlyList<AnswerKey> others, ItemOrder order, CancellationToken cancellationToken = default);
}
