namespace Erinnerfant.Models.Quiz;

/// <summary>The loaded question catalog (issue #44): questions, sources with licenses and reserved slots.</summary>
/// <param name="CatalogVersion">The content version, e.g. <c>1.0.0</c>.</param>
/// <param name="Questions">All questions.</param>
/// <param name="Sources">The sources with their licenses.</param>
/// <param name="ReservedSlots">The reserved free identifier blocks.</param>
public sealed record QuestionCatalog(
    string CatalogVersion,
    IReadOnlyList<CatalogQuestion> Questions,
    IReadOnlyList<QuestionCatalogSourceInfo> Sources,
    IReadOnlyList<ReservedQuestionSlot> ReservedSlots)
{
    /// <summary>Gets an empty catalog, used when the asset cannot be read.</summary>
    public static QuestionCatalog Empty { get; } = new(string.Empty, [], [], []);
}
