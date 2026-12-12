namespace Erinnerfant.Models.Quiz;

/// <summary>A multiple-choice question of the question catalog (issue #44).</summary>
/// <param name="Id">The stable identifier, e.g. <c>AW-0001</c>; never renumbered.</param>
/// <param name="Topic">The topic.</param>
/// <param name="Difficulty">The difficulty.</param>
/// <param name="Question">The German question.</param>
/// <param name="CorrectAnswer">The right answer.</param>
/// <param name="WrongAnswers">Exactly three plausible wrong answers.</param>
/// <param name="Source">The origin of the question.</param>
/// <param name="License">The SPDX-like license key of the question, e.g. <c>CC-BY-SA-4.0</c>.</param>
/// <param name="SourceReference">The provenance, e.g. a Wikidata Q-ID or the OpenTDB category and original text.</param>
public sealed record CatalogQuestion(
    string Id,
    QuestionTopic Topic,
    QuestionDifficulty Difficulty,
    string Question,
    string CorrectAnswer,
    IReadOnlyList<string> WrongAnswers,
    QuestionSource Source,
    string License,
    string SourceReference);
