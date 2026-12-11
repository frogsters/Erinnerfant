using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The main user's personal best of one game, kept on the device; no competition, just a personal record (issue #27).
/// </summary>
public class QuizHighScore
{
    /// <summary>Gets or sets the game; one record per game.</summary>
    [PrimaryKey]
    public QuizType QuizType { get; set; }

    /// <summary>Gets or sets the best score from 0 to 100.</summary>
    public double BestScore { get; set; }

    /// <summary>Gets or sets the difficulty level of the best score.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets how long the best round took, in seconds.</summary>
    public double DurationSeconds { get; set; }

    /// <summary>Gets or sets the highest difficulty level ever finished.</summary>
    public int HighestLevelCompleted { get; set; }

    /// <summary>Gets or sets when the best score was achieved, in UTC.</summary>
    public DateTime AchievedAtUtc { get; set; }
}
