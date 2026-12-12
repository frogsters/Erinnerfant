namespace Erinnerfant.Services.Matching;

/// <summary>
/// What counts as a right answer to one question (issue #35): accepted answers and synonyms, optional known wrong
/// answers, or an expected yes/no.
/// </summary>
/// <param name="Accepted">The accepted answers and synonyms, e.g. "Kaffee", "einen Kaffee", or "3".</param>
/// <param name="Rejected">Known wrong answers, so a clear wrong answer is told apart from an unknown one.</param>
/// <param name="ExpectedPolarity">The expected yes/no for a yes/no question, otherwise <c>null</c>.</param>
/// <param name="IgnoreOrder">Whether several numbers may be named in any order, e.g. the faces of several dice.</param>
/// <param name="Question">The question text, only handed to an optional AI fallback as context.</param>
public sealed record AnswerKey(
    IReadOnlyList<string> Accepted,
    IReadOnlyList<string>? Rejected = null,
    AnswerPolarity? ExpectedPolarity = null,
    bool IgnoreOrder = false,
    string? Question = null)
{
    /// <summary>Creates a key accepting any of <paramref name="accepted"/>.</summary>
    public static AnswerKey Of(params string[] accepted) => new(accepted);

    /// <summary>Creates the key of a yes/no question.</summary>
    public static AnswerKey YesNo(bool expectedYes, string? question = null) =>
        new([], ExpectedPolarity: expectedYes ? AnswerPolarity.Yes : AnswerPolarity.No, Question: question);
}
