namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of "Blitzschnell" (issue #47): from six large red fields in the middle with calm
/// waits up to twelve small fields at changing places, longer and more varied waits and short yellow flashes before
/// half of them. Never generate levels at random.
/// </summary>
public static class ReactionTestLevelCatalog
{
    private const int SeedBase = 47_000;

    private static readonly ReactionTestLevel[] AllLevels =
    [
        // Levels 1–3: a large field in the middle.
        Level(1, 6, 0.42, 1500, 2500, 0, 0, 3000, false, 1000),
        Level(2, 6, 0.38, 1500, 3000, 0, 0, 3000, false, 950),
        Level(3, 8, 0.34, 1500, 3500, 0, 0, 2750, false, 900),

        // Levels 4–5: the field appears at changing places.
        Level(4, 8, 0.30, 1500, 3500, 0, 0, 2500, true, 850),
        Level(5, 8, 0.27, 2000, 4000, 0, 0, 2500, true, 800),

        // Levels 6–10: short yellow flashes before some fields, smaller fields, rarer appearances.
        Level(6, 10, 0.24, 2000, 4500, 2, 400, 2250, true, 750),
        Level(7, 10, 0.22, 2000, 5000, 3, 350, 2000, true, 700),
        Level(8, 10, 0.20, 2500, 5500, 4, 300, 2000, true, 650),
        Level(9, 12, 0.18, 2500, 6000, 5, 300, 1750, true, 600),
        Level(10, 12, 0.16, 2500, 6500, 6, 250, 1500, true, 550)
    ];

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<ReactionTestLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension, so this is the highest level.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static ReactionTestLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>Gets the fixed seed of the trial sequence of <paramref name="level"/>.</summary>
    public static int SeedFor(int level) => SeedBase + Get(level).Level;

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the red field starts changing
    /// its place or the yellow flashes start. Level 1 is never a jump.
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
        return (current.MovesTarget && !previous.MovesTarget) || (current.HasDistractors && !previous.HasDistractors);
    }

    private static ReactionTestLevel Level(
        int level, int trials, double size, int minWaitMs, int maxWaitMs, int distractors, int flashMs, int windowMs, bool moves, int referenceMs) =>
        new(
            level,
            trials,
            size,
            TimeSpan.FromMilliseconds(minWaitMs),
            TimeSpan.FromMilliseconds(maxWaitMs),
            distractors,
            TimeSpan.FromMilliseconds(flashMs),
            TimeSpan.FromMilliseconds(windowMs),
            moves,
            TimeSpan.FromMilliseconds(referenceMs));
}
