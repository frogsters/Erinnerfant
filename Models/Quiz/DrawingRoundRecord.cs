using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The silent stroke record of one finished "Malstunde" round of the main user (issue #48): the stroke guidance over
/// weeks lets the admin follow changes in fine motor skills such as tremor and stability; never shown to the player.
/// </summary>
public class DrawingRoundRecord
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets when the round ended, in UTC.</summary>
    [Indexed]
    public DateTime RecordedAtUtc { get; set; }

    /// <summary>Gets or sets the level.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets the drawn figure.</summary>
    public DrawingFigure Figure { get; set; }

    /// <summary>Gets or sets the number of strokes.</summary>
    public int StrokeCount { get; set; }

    /// <summary>Gets or sets the share of the template that was traced, from 0 to 1.</summary>
    public double Coverage { get; set; }

    /// <summary>Gets or sets the share of the drawn line that stayed near the template, from 0 to 1 (stability).</summary>
    public double Precision { get; set; }

    /// <summary>Gets or sets the mean distance of the drawn line from the template, relative to the side of the area.</summary>
    public double MeanDeviation { get; set; }

    /// <summary>Gets or sets the mean jitter of the drawn line around its smoothed course, relative to the side of the area.</summary>
    public double Tremor { get; set; }

    /// <summary>Gets or sets the parts drawn completely.</summary>
    public int CompletedParts { get; set; }

    /// <summary>Gets or sets the parts of the figure.</summary>
    public int PartCount { get; set; }

    /// <summary>Gets or sets the drawing time in seconds.</summary>
    public double DurationSeconds { get; set; }
}
