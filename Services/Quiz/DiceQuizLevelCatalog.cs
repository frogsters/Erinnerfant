using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of the "Durchgerüttelt" (issue #35): the items grow from 1 to 4 and the
/// intermediate questions from 3 over 5 and 7 to 8. Every second level is one step harder; the second level of a pair
/// shows the items a little shorter. The stimulus mode is not chosen by the player but follows from the level number.
/// </summary>
public static class DiceQuizLevelCatalog
{
    private static readonly DiceQuizLevel[] AllLevels =
    [
        L(1, 1, 3, 8), L(2, 1, 3, 6), L(3, 1, 5, 8), L(4, 1, 5, 6),
        L(5, 2, 3, 10), L(6, 2, 3, 8), L(7, 2, 5, 10), L(8, 2, 5, 8),
        L(9, 2, 7, 10), L(10, 3, 3, 12), L(11, 3, 5, 12), L(12, 3, 5, 10),
        L(13, 3, 7, 12), L(14, 3, 7, 10), L(15, 4, 5, 14), L(16, 4, 5, 12),
        L(17, 4, 7, 14), L(18, 4, 7, 12), L(19, 4, 8, 14), L(20, 4, 8, 12)
    ];

    /// <summary>Gets all levels in ascending order.</summary>
    public static IReadOnlyList<DiceQuizLevel> Levels => AllLevels;

    /// <summary>Gets the number of standard levels; the game has no extension.</summary>
    public static int StandardLevelCount => AllLevels.Length;

    /// <summary>Gets the highest level.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>
    /// Gets the stimulus mode of <paramref name="level"/>: the six modes rotate with the level number in the order dice,
    /// symbols, colors, numbers, words and animal sounds, so level 1 is dice, level 6 animal sounds and level 7 dice again.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static DiceQuizMode ModeFor(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return (DiceQuizMode)((level - 1) % Enum.GetValues<DiceQuizMode>().Length);
    }

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static DiceQuizLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: more items have to be
    /// remembered, or there are more intermediate questions than in any earlier level. Level 1 is never a jump.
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
        var mostDistractorsBefore = AllLevels.Where(l => l.Level < level).Max(l => l.DistractorCount);
        return current.ItemCount > previous.ItemCount || current.DistractorCount > mostDistractorsBefore;
    }

    private static DiceQuizLevel L(int level, int items, int distractors, int seconds) =>
        new(level, items, distractors, TimeSpan.FromSeconds(seconds));
}
