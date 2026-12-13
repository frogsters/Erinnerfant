using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The silent record of one finished "Durchgerüttelt" round of the main user (issue #35): with the number of intermediate
/// questions and the recall hit rate it gives the distraction resistance; never shown to the player.
/// </summary>
public class DiceQuizRoundRecord
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets when the round ended, in UTC.</summary>
    [Indexed]
    public DateTime RecordedAtUtc { get; set; }

    /// <summary>Gets or sets the level.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets the stimulus mode.</summary>
    public DiceQuizMode Mode { get; set; }

    /// <summary>Gets or sets the number of remembered items.</summary>
    public int ItemCount { get; set; }

    /// <summary>Gets or sets the number of intermediate questions.</summary>
    public int DistractorCount { get; set; }

    /// <summary>Gets or sets the recall hit rate, from 0 to 1.</summary>
    public double RecallAccuracy { get; set; }

    /// <summary>Gets or sets the profile answers compared with an earlier answer in the round.</summary>
    public int ProfileAnswersCompared { get; set; }

    /// <summary>Gets or sets the compared profile answers that agreed.</summary>
    public int ProfileAnswersConsistent { get; set; }

    /// <summary>Gets or sets the age of the player in years when the round was played (issue #94); <c>null</c> when unknown.</summary>
    public int? PlayerAgeYears { get; set; }
}
