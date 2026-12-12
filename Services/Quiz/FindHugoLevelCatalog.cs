namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of "Finde Hugo" (issue #28): from 2×2 up to 5×5 cards. Levels 1–5 use small
/// boards that the player turns face down by hand without any time limit; from level 6 the cards turn by themselves
/// after a calm preview, the boards grow and the person appears up to three times. Never generate levels at random.
/// </summary>
public static class FindHugoLevelCatalog
{
    /// <summary>The last level whose cards are turned by hand.</summary>
    public const int LastManualFlipLevel = 5;

    /// <summary>The first level whose coasters are scattered freely on the table instead of lying in a grid.</summary>
    public const int FirstScatteredLevel = 5;

    private static readonly FindHugoLevel[] AllLevels =
    [
        // Levels 1–5: small boards, turned by hand when the player is ready.
        Manual(1, 2, 2, 1),
        Manual(2, 2, 3, 1),
        Manual(3, 2, 3, 2),
        Manual(4, 3, 3, 1),
        Manual(5, 3, 3, 2),

        // Levels 6–9: the cards turn by themselves after the preview.
        Timed(6, 3, 3, 1, 15),
        Timed(7, 3, 4, 1, 15),
        Timed(8, 3, 4, 2, 14),
        Timed(9, 3, 4, 2, 12),

        // Levels 10–13: 4×4 with up to three copies.
        Timed(10, 4, 4, 1, 16),
        Timed(11, 4, 4, 2, 15),
        Timed(12, 4, 4, 3, 14),
        Timed(13, 4, 4, 3, 12),

        // Levels 14–16: 4×5.
        Timed(14, 4, 5, 2, 16),
        Timed(15, 4, 5, 3, 15),
        Timed(16, 4, 5, 3, 13),

        // Levels 17–20: 5×5 with a progressively shorter preview.
        Timed(17, 5, 5, 2, 18),
        Timed(18, 5, 5, 3, 16),
        Timed(19, 5, 5, 3, 14),
        Timed(20, 5, 5, 3, 12)
    ];

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<FindHugoLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension, so this is the highest level.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static FindHugoLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the board grows to a new,
    /// larger square step (2 to 3, 3 to 4, 4 to 5 columns), the coasters start lying scattered on the table or the cards
    /// start turning by themselves. Level 1 is never a jump.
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
        return current.Columns > previous.Columns
            || (!previous.IsScattered && current.IsScattered)
            || (previous.IsManualFlip && !current.IsManualFlip);
    }

    private static FindHugoLevel Manual(int level, int columns, int rows, int copies) =>
        new(level, columns, rows, copies, PreviewTime: null, ReferenceTime(columns * rows, copies));

    private static FindHugoLevel Timed(int level, int columns, int rows, int copies, int previewSeconds) =>
        new(level, columns, rows, copies, TimeSpan.FromSeconds(previewSeconds), ReferenceTime(columns * rows, copies));

    private static TimeSpan ReferenceTime(int cards, int copies) => TimeSpan.FromSeconds(4 + cards + (3 * copies));
}
