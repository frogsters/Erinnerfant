using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// One score of the main user in the mandatory schema of issue #26: value, cognitive dimension, source, difficulty and
/// the moment with its local hour of day, so caregivers can see patterns over the day. Only the main user's results are
/// stored; guests never write scores.
/// </summary>
public class ScoreEntry
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the score from 0 (lowest) to 100 (best).</summary>
    public double ScoreValue { get; set; }

    /// <summary>Gets or sets the cognitive dimension the score belongs to.</summary>
    [Indexed]
    public CognitiveDimension CognitiveDimension { get; set; }

    /// <summary>Gets or sets the kind of activity that produced the score.</summary>
    public ScoreSourceType SourceType { get; set; }

    /// <summary>Gets or sets the quiz game for <see cref="ScoreSourceType.Quiz"/>, otherwise <see cref="QuizType.None"/>.</summary>
    [Indexed]
    public QuizType QuizType { get; set; }

    /// <summary>Gets or sets the difficulty level the result was achieved at, starting at 1.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets when the result was recorded, in UTC.</summary>
    [Indexed]
    public DateTime RecordedAtUtc { get; set; }

    /// <summary>Gets or sets the local hour of day (0–23) of <see cref="RecordedAtUtc"/>.</summary>
    public int LocalHourOfDay { get; set; }

    /// <summary>Gets or sets the share of correct answers or correctly placed pieces, from 0 to 1.</summary>
    public double Accuracy { get; set; }

    /// <summary>Gets or sets how long the round took, in seconds.</summary>
    public double DurationSeconds { get; set; }

    /// <summary>Gets or sets the number of moves or answers the round took.</summary>
    public int Moves { get; set; }

    /// <summary>Gets or sets a value indicating whether the round was finished, rather than ended by its time limit.</summary>
    public bool IsCompleted { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded the score from evaluation; a soft flag, the entry is
    /// kept for audit.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }
}
