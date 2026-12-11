using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// What every part of the training system needs to know about one game (issue #26): the cognitive dimension it trains
/// and its level range.
/// </summary>
/// <param name="QuizType">The game.</param>
/// <param name="Dimension">The cognitive dimension the game's scores belong to.</param>
/// <param name="StandardLevelCount">The number of standard levels everyone can choose.</param>
/// <param name="MaxLevel">The highest level including the optional extension.</param>
public sealed record QuizDefinition(QuizType QuizType, CognitiveDimension Dimension, int StandardLevelCount, int MaxLevel)
{
    /// <summary>Gets the highest level that can be chosen, with or without the unlocked extension.</summary>
    public int GetMaxSelectableLevel(bool isExtensionUnlocked) => isExtensionUnlocked ? MaxLevel : StandardLevelCount;
}
