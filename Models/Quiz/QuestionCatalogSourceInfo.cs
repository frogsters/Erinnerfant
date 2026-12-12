namespace Erinnerfant.Models.Quiz;

/// <summary>The license and attribution of one source of the question catalog (issue #44).</summary>
/// <param name="Source">The source.</param>
/// <param name="Name">The display name.</param>
/// <param name="Url">The official page of the source.</param>
/// <param name="License">The license key, e.g. <c>CC0-1.0</c>.</param>
/// <param name="Attribution">The attribution text to show when the questions are passed on.</param>
public sealed record QuestionCatalogSourceInfo(QuestionSource Source, string Name, string Url, string License, string Attribution);
