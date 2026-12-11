using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Builds score history for the quiz engine tests.</summary>
internal static class QuizTestData
{
    public static readonly TimeZoneInfo Vienna = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vienna");

    public static ScoreEntry Score(DateTime atUtc, double value, int level, bool isCompleted = true) => new()
    {
        Id = Guid.NewGuid(),
        ScoreValue = value,
        CognitiveDimension = CognitiveDimension.SpatialOrientation,
        SourceType = ScoreSourceType.Quiz,
        QuizType = QuizType.ImagePuzzle,
        DifficultyLevel = level,
        RecordedAtUtc = atUtc,
        LocalHourOfDay = atUtc.Hour,
        Accuracy = isCompleted ? 1 : 0.5,
        DurationSeconds = 60,
        Moves = 10,
        IsCompleted = isCompleted
    };

    public static GameAbortEntry Abort(DateTime atUtc, int level) => new()
    {
        Id = Guid.NewGuid(),
        QuizType = QuizType.ImagePuzzle,
        RecordedAtUtc = atUtc,
        LocalHourOfDay = atUtc.Hour,
        DifficultyLevel = level,
        Trigger = GameAbortTrigger.EndedByUser
    };
}
