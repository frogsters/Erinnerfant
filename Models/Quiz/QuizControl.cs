using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The admin's control over the adaptive engine for one game (issue #26 section 6): pause the adaptation or fix the
/// level by hand.
/// </summary>
public class QuizControl
{
    /// <summary>Gets or sets the game; one record per game.</summary>
    [PrimaryKey]
    public QuizType QuizType { get; set; }

    /// <summary>Gets or sets a value indicating whether the adaptive engine is paused and keeps the last level.</summary>
    public bool IsAdaptationPaused { get; set; }

    /// <summary>Gets or sets the level the admin fixed, or <c>null</c> to let the adaptive engine decide.</summary>
    public int? ManualLevel { get; set; }
}
