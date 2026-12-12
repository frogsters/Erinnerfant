using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of "Malstunde" (issue #48): from a single circle with a clear template through
/// familiar symbols up to a house with windows and door drawn from memory. Never generate levels at random.
/// </summary>
public static class DrawingLevelCatalog
{
    private static readonly DrawingLevel[] AllLevels =
    [
        // Levels 1–3: simple shapes with a clear template and the most generous tolerance.
        Level(1, DrawingFigure.Circle, DrawingGuideMode.Full, 0.1, 0.55),
        Level(2, DrawingFigure.Square, DrawingGuideMode.Full, 0.1, 0.55),
        Level(3, DrawingFigure.Triangle, DrawingGuideMode.Full, 0.095, 0.6),

        // Levels 4–5: familiar symbols, the house with two elements.
        Level(4, DrawingFigure.Heart, DrawingGuideMode.Full, 0.09, 0.6),
        Level(5, DrawingFigure.House, DrawingGuideMode.Full, 0.09, 0.6),

        // Levels 6–9: only a faint template and figures of several elements.
        Level(6, DrawingFigure.Sun, DrawingGuideMode.Faint, 0.085, 0.6),
        Level(7, DrawingFigure.DetailedHouse, DrawingGuideMode.Faint, 0.08, 0.65),
        Level(8, DrawingFigure.Flower, DrawingGuideMode.Faint, 0.08, 0.65),
        Level(9, DrawingFigure.Tree, DrawingGuideMode.Faint, 0.075, 0.65),

        // Level 10: the house is shown, then drawn from memory.
        Level(10, DrawingFigure.DetailedHouse, DrawingGuideMode.Memory, 0.09, 0.55, memorizeSeconds: 12)
    ];

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<DrawingLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension, so this is the highest level.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static DrawingLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the template changes how it is
    /// shown. Level 1 is never a jump.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static bool IsDifficultyJump(int level) => level > 1 && Get(level).GuideMode != Get(level - 1).GuideMode;

    private static DrawingLevel Level(int level, DrawingFigure figure, DrawingGuideMode mode, double tolerance, double threshold, int memorizeSeconds = 0) =>
        new(level, figure, mode, tolerance, threshold, TimeSpan.FromSeconds(memorizeSeconds));
}
