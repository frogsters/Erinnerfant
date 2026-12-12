namespace Erinnerfant.Services.Matching;

/// <summary>The result of matching one answer (issue #35).</summary>
/// <param name="Outcome">Matched, rejected or unknown.</param>
/// <param name="NormalizedInput">The normalized input.</param>
/// <param name="MatchedAnswer">The accepted or rejected answer the decision was based on, if any.</param>
/// <param name="Polarity">The yes/no the input said, if any.</param>
/// <param name="ResolvedByAi">Whether the optional AI fallback rephrased an unknown input before it matched.</param>
public sealed record MatchResult(
    MatchOutcome Outcome,
    string NormalizedInput,
    string? MatchedAnswer = null,
    AnswerPolarity Polarity = AnswerPolarity.None,
    bool ResolvedByAi = false)
{
    /// <summary>Gets a value indicating whether the answer counts as right.</summary>
    public bool IsMatch => Outcome == MatchOutcome.Matched;
}

/// <summary>The result of matching an answer that names several remembered items (issue #35).</summary>
/// <param name="Outcome">Matched when every item was named, rejected when items were recognized but not all, otherwise unknown.</param>
/// <param name="Hits">The expected items named.</param>
/// <param name="Expected">The number of expected items.</param>
/// <param name="ResolvedByAi">Whether the optional AI fallback rephrased an unknown input before it matched.</param>
public sealed record ListMatchResult(MatchOutcome Outcome, int Hits, int Expected, bool ResolvedByAi = false)
{
    /// <summary>Gets the share of expected items named, from 0 to 1.</summary>
    public double Accuracy => Expected == 0 ? 0 : (double)Hits / Expected;
}

/// <summary>How the remembered numbers of a list answer are compared.</summary>
public enum ItemOrder
{
    /// <summary>Items may be named in any order, e.g. dice, symbols or words.</summary>
    Any,

    /// <summary>Digits count by position, e.g. a number combination.</summary>
    Ordered
}
