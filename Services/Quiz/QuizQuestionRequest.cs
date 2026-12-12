using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>What a quiz round asks an <see cref="IQuizQuestionSource"/> for (issue #49).</summary>
/// <param name="Day">The local day of the round; the diary source asks about the days before it.</param>
/// <param name="Count">The number of prompts wanted.</param>
/// <param name="Variant">Changes the deterministic choice, e.g. for "Nochmal" on the same day.</param>
/// <param name="Topics">The catalog topics, or <c>null</c> for the source's defaults.</param>
/// <param name="Difficulty">The catalog difficulty, or <c>null</c> for all.</param>
public sealed record QuizQuestionRequest(
    DateOnly Day,
    int Count,
    int Variant = 0,
    IReadOnlyList<QuestionTopic>? Topics = null,
    QuestionDifficulty? Difficulty = null)
{
    /// <summary>Gets the seed of the deterministic choice: the same day and variant always give the same round.</summary>
    public int Seed => unchecked((Day.DayNumber * 397) + Variant);
}
