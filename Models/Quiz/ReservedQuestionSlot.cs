namespace Erinnerfant.Models.Quiz;

/// <summary>A reserved, still free block of question identifiers for later extensions (issue #44).</summary>
/// <param name="Prefix">The identifier prefix, e.g. <c>AW</c>.</param>
/// <param name="Topic">The existing topic of the block, or <c>null</c> for a future topic.</param>
/// <param name="FirstNumber">The first free number.</param>
/// <param name="LastNumber">The last free number.</param>
/// <param name="Purpose">What the block is kept for.</param>
public sealed record ReservedQuestionSlot(string Prefix, QuestionTopic? Topic, int FirstNumber, int LastNumber, string Purpose)
{
    /// <summary>Returns whether the identifier lies within this block.</summary>
    /// <param name="id">The question identifier, e.g. <c>AW-0420</c>.</param>
    public bool Contains(string id) =>
        QuestionId.TryParse(id, out var prefix, out var number)
        && prefix == Prefix
        && number >= FirstNumber
        && number <= LastNumber;
}
