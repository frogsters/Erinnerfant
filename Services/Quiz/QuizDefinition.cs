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
/// <param name="SecondaryDimension">
/// A further dimension the game trains, or <c>null</c>; the scores belong to <paramref name="Dimension"/>, while the
/// adaptive engine also weighs this one when it chooses the next game.
/// </param>
public sealed record QuizDefinition(QuizType QuizType, CognitiveDimension Dimension, int StandardLevelCount, int MaxLevel, CognitiveDimension? SecondaryDimension = null)
{
    /// <summary>Gets every dimension the game trains, the scored one first.</summary>
    public IReadOnlyList<CognitiveDimension> Dimensions => SecondaryDimension is { } secondary ? [Dimension, secondary] : [Dimension];

    /// <summary>Gets the highest level that can be chosen, with or without the unlocked extension.</summary>
    public int GetMaxSelectableLevel(bool isExtensionUnlocked) => isExtensionUnlocked ? MaxLevel : StandardLevelCount;
}
