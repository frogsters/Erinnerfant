using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The adaptive engine's decision for the next round of one game (issue #26).
/// </summary>
/// <param name="QuizType">The game.</param>
/// <param name="Level">The level to play next.</param>
/// <param name="MaxSelectableLevel">The highest level the player can choose by hand right now.</param>
/// <param name="IsExtensionUnlocked">Whether the levels beyond the standard ones are unlocked by stably high scores.</param>
/// <param name="Reason">Why the engine chose <paramref name="Level"/>.</param>
public sealed record QuizRecommendation(
    QuizType QuizType,
    int Level,
    int MaxSelectableLevel,
    bool IsExtensionUnlocked,
    QuizRecommendationReason Reason);

/// <summary>
/// Why the adaptive engine chose a level.
/// </summary>
public enum QuizRecommendationReason
{
    /// <summary>No scored round yet: the game starts at level 1.</summary>
    FirstRound,

    /// <summary>The latest rounds were neither strong nor weak enough for a change.</summary>
    Kept,

    /// <summary>The latest rounds at the current level were strong.</summary>
    Raised,

    /// <summary>The latest round was weak or unfinished.</summary>
    Eased,

    /// <summary>Several aborts since the latest round: a soft warning of overload or fatigue.</summary>
    EasedAfterAborts,

    /// <summary>The admin paused the adaptation, the last level is kept.</summary>
    Paused,

    /// <summary>The admin fixed the level by hand.</summary>
    ManualOverride,

    /// <summary>
    /// The latest round was played well on a higher level chosen by hand: the level rises by one only (issue #57).
    /// </summary>
    RaisedAfterManualLevel,

    /// <summary>
    /// The latest round was played on a level chosen by hand: the recommended level is kept (issue #57).
    /// </summary>
    KeptAfterManualLevel
}
