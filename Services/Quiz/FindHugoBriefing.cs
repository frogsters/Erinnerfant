using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing shown in large type before every "Finde Hugo" round and read aloud on request (issues #26,
/// #28): two to three sentences on the cards, the person to find and how the cards are turned.
/// </summary>
public static class FindHugoBriefing
{
    /// <summary>Gets the briefing of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="targetName">The name of the person to find.</param>
    public static string For(FindHugoLevel level, string targetName)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var sentences = new List<string>
        {
            level.TargetCopies == 1
                ? string.Format(culture, AppResources.FindHugoBriefingGoalFormat, level.CardCount, targetName)
                : string.Format(culture, AppResources.FindHugoBriefingCopiesFormat, level.CardCount, targetName, level.TargetCopies),
            level.PreviewTime is { } preview
                ? string.Format(culture, AppResources.FindHugoBriefingTimedFormat, ImagePuzzleBriefing.FormatDuration(preview))
                : AppResources.FindHugoBriefingManual
        };
        // A clear difficulty jump gets a short notice in front, ending with a colon so it adds no sentence.
        return LevelBriefing.WithDifficultyNotice(string.Join(' ', sentences), FindHugoLevelCatalog.IsDifficultyJump(level.Level));
    }
}
