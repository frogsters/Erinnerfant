namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of "Startampel" (issue #45): from eight calm tasks with long answer times and
/// all five starting lights up to sixteen brisk tasks with many interference traps, a changing number of lights and
/// shuffled color buttons. Never generate levels at random.
/// </summary>
public static class StroopLevelCatalog
{
    private const int SeedBase = 45_000;

    private static readonly StroopLevel[] AllLevels =
    [
        // Levels 1–3: all five lights, fixed buttons, mostly congruent words.
        Level(1, 8, 2, 0, 5, 5, 700, 6000, false, 1800),
        Level(2, 8, 3, 0, 5, 5, 650, 5500, false, 1700),
        Level(3, 10, 4, 1, 5, 5, 600, 5000, false, 1600),

        // Levels 4–5: the number of lights starts changing.
        Level(4, 10, 5, 1, 3, 5, 600, 4500, false, 1500),
        Level(5, 12, 6, 2, 3, 5, 550, 4000, false, 1400),

        // Levels 6–10: shuffled buttons, more traps, shorter answer times.
        Level(6, 12, 7, 2, 2, 5, 500, 3500, true, 1300),
        Level(7, 12, 8, 3, 2, 5, 500, 3000, true, 1200),
        Level(8, 14, 10, 3, 1, 5, 450, 2750, true, 1100),
        Level(9, 14, 11, 4, 1, 5, 400, 2500, true, 1000),
        Level(10, 16, 13, 5, 1, 5, 400, 2250, true, 900)
    ];

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<StroopLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension, so this is the highest level.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static StroopLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>Gets the fixed seed of the task sequence of <paramref name="level"/>.</summary>
    public static int SeedFor(int level) => SeedBase + Get(level).Level;

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the number of starting lights
    /// starts changing or the color buttons start changing their places. Level 1 is never a jump.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static bool IsDifficultyJump(int level)
    {
        var current = Get(level);
        if (level == 1)
        {
            return false;
        }

        var previous = Get(level - 1);
        return (current.HasVaryingLights && !previous.HasVaryingLights) || (current.ShufflesButtons && !previous.ShufflesButtons);
    }

    private static StroopLevel Level(
        int level, int trials, int incongruent, int traps, int minLights, int maxLights, int intervalMs, int windowMs, bool shuffles, int referenceMs) =>
        new(
            level,
            trials,
            incongruent,
            traps,
            minLights,
            maxLights,
            TimeSpan.FromMilliseconds(intervalMs),
            TimeSpan.FromMilliseconds(windowMs),
            shuffles,
            TimeSpan.FromMilliseconds(referenceMs));
}
