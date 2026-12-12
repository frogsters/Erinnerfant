using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing shown in large type before every picture puzzle round and read aloud on request (issues
/// #26, #27): two to three sentences explaining the goal and what is new at the level.
/// </summary>
public static class ImagePuzzleBriefing
{
    /// <summary>Gets the briefing of a level.</summary>
    public static string For(ImagePuzzleLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var sentences = new List<string>
        {
            string.Format(culture, AppResources.PuzzleBriefingGoalFormat, level.PieceCount)
        };

        if (level.ShowsHelperGrid)
        {
            sentences.Add(AppResources.PuzzleBriefingHelperGrid);
        }

        if (level.RotatesPieces)
        {
            sentences.Add(AppResources.PuzzleBriefingRotation);
        }

        sentences.Add(level.TimeLimit is { } limit
            ? string.Format(culture, AppResources.PuzzleBriefingTimeLimitFormat, FormatDuration(limit))
            : AppResources.PuzzleBriefingNoTimeLimit);

        // The helper grid (levels 1–2) and the rotation (from level 5) never meet, so there are at most three sentences.
        // A clear difficulty jump gets a short notice in front, ending with a colon so it adds no sentence.
        return LevelBriefing.WithDifficultyNotice(string.Join(' ', sentences), ImagePuzzleLevelCatalog.IsDifficultyJump(level.Level));
    }

    /// <summary>Formats a time limit in words, e.g. "3 Minuten" or "3 Minuten 20 Sekunden".</summary>
    public static string FormatDuration(TimeSpan duration)
    {
        var culture = CultureInfo.CurrentCulture;
        var minutes = (int)duration.TotalMinutes;
        var seconds = duration.Seconds;
        return (minutes, seconds) switch
        {
            (0, _) => string.Format(culture, AppResources.DurationSecondsFormat, seconds),
            (_, 0) => string.Format(culture, AppResources.DurationMinutesFormat, minutes),
            _ => string.Format(culture, AppResources.DurationMinutesSecondsFormat, minutes, seconds)
        };
    }
}
