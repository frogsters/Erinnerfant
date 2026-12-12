namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed, deterministic level table of the picture puzzle (issues #26, #27): ten standard levels and an optional
/// extension that only unlocks with stably high scores. Never generate levels at random: level N must always be the
/// same parameter combination, otherwise scores of different weeks are no longer comparable.
/// </summary>
public static class ImagePuzzleLevelCatalog
{
    /// <summary>The number of standard levels everyone can choose.</summary>
    public const int StandardLevelCount = 10;

    private static readonly ImagePuzzleLevel[] AllLevels =
    [
        // Levels 1–2: 3×3 with the helper grid showing the target outline.
        new(1, 3, ShowsHelperGrid: true, RotatesPieces: false, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(90)),
        new(2, 3, ShowsHelperGrid: true, RotatesPieces: false, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(75)),

        // Levels 3–4: the helper grid is gone.
        new(3, 3, ShowsHelperGrid: false, RotatesPieces: false, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(90)),
        new(4, 3, ShowsHelperGrid: false, RotatesPieces: false, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(75)),

        // Levels 5–6: rotated pieces.
        new(5, 3, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(120)),
        new(6, 3, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: null, ReferenceTime: TimeSpan.FromSeconds(100)),

        // Level 7: a time limit.
        new(7, 3, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromMinutes(3), ReferenceTime: TimeSpan.FromSeconds(100)),

        // Levels 8–10: 4×4 with a progressively tighter time limit.
        new(8, 4, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromMinutes(5), ReferenceTime: TimeSpan.FromSeconds(200)),
        new(9, 4, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromMinutes(4), ReferenceTime: TimeSpan.FromSeconds(170)),
        new(10, 4, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromSeconds(200), ReferenceTime: TimeSpan.FromSeconds(150)),

        // Optional extension: 5×5, only unlocked while the spatial orientation scores are stably high.
        new(11, 5, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromMinutes(7), ReferenceTime: TimeSpan.FromSeconds(300)),
        new(12, 5, ShowsHelperGrid: false, RotatesPieces: true, TimeLimit: TimeSpan.FromMinutes(6), ReferenceTime: TimeSpan.FromSeconds(260))
    ];

    /// <summary>Gets all levels in ascending order, the standard levels first.</summary>
    public static IReadOnlyList<ImagePuzzleLevel> Levels => AllLevels;

    /// <summary>Gets the highest level of the optional extension.</summary>
    public static int MaxLevel => AllLevels[^1].Level;

    /// <summary>Gets the parameters of <paramref name="level"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    public static ImagePuzzleLevel Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxLevel);
        return AllLevels[level - 1];
    }

    /// <summary>Gets the highest level that can be chosen, with or without the unlocked extension.</summary>
    public static int GetMaxSelectableLevel(bool isExtensionUnlocked) => isExtensionUnlocked ? MaxLevel : StandardLevelCount;

    /// <summary>
    /// Gets whether <paramref name="level"/> is clearly harder than the level before it: the photo is cut into more
    /// pieces, the helper grid disappears, turned pieces start or a time limit begins. Level 1 is never a jump.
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
        return current.GridSize > previous.GridSize
            || (previous.ShowsHelperGrid && !current.ShowsHelperGrid)
            || (!previous.RotatesPieces && current.RotatesPieces)
            || (!previous.HasTimeLimit && current.HasTimeLimit);
    }

    /// <summary>Limits <paramref name="level"/> to the levels that can be chosen.</summary>
    public static int Clamp(int level, bool isExtensionUnlocked) => Math.Clamp(level, 1, GetMaxSelectableLevel(isExtensionUnlocked));
}
