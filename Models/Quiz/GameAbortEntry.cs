using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// One game the main user ended early (issue #26). Aborts are no cognitive score but a soft warning signal for the
/// adaptive engine: frequent aborts may point to overload or fatigue. Guests never write aborts.
/// </summary>
public class GameAbortEntry
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the game that was ended.</summary>
    [Indexed]
    public QuizType QuizType { get; set; }

    /// <summary>Gets or sets when the game was ended, in UTC.</summary>
    [Indexed]
    public DateTime RecordedAtUtc { get; set; }

    /// <summary>Gets or sets the local hour of day (0–23) of <see cref="RecordedAtUtc"/>.</summary>
    public int LocalHourOfDay { get; set; }

    /// <summary>Gets or sets the difficulty level of the ended game.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets the reason the user chose, or <c>null</c> for a plain abort.</summary>
    public AbortReason? AbortReason { get; set; }

    /// <summary>Gets or sets what ended the game.</summary>
    public GameAbortTrigger Trigger { get; set; }

    /// <summary>Gets or sets the age of the player in years when the game was ended (issue #94); <c>null</c> when unknown.</summary>
    public int? PlayerAgeYears { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded the abort from evaluation; a soft flag, the entry is
    /// kept for audit.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }
}
