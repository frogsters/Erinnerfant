namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of "Klangfolge" (issue #46): level 1 plays one tone, level 10 ten tones. Never
/// generate levels at random.
/// </summary>
public static class SimonSaysLevelCatalog
{
    /// <summary>The longest sequence that is still a comfortable span for the auditory working memory; longer ones are a clear jump.</summary>
    public const int ComfortableSpan = 4;

    private const int SeedBase = 46_000;

    private static readonly SimonSaysLevel[] AllLevels = Enumerable.Range(1, 10).Select(l => new SimonSaysLevel(l, l)).ToArray();

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<SimonSaysLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension, so this is the highest level.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static SimonSaysLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>Gets the fixed seed of the sequences of <paramref name="level"/>.</summary>
    public static int SeedFor(int level) => SeedBase + Get(level).Level;

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the first level whose
    /// sequences are longer than <see cref="ComfortableSpan"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static bool IsDifficultyJump(int level) => Get(level).SequenceLength == ComfortableSpan + 1;
}
