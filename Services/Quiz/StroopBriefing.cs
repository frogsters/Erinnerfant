using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing of "Startampel" (issues #26, #45), shown in large type and read aloud at every level start:
/// the rule, the number of tasks and the answer time, plus the new difficulty of the level.
/// </summary>
public static class StroopBriefing
{
    /// <summary>Gets the briefing of a level.</summary>
    /// <param name="level">The level.</param>
    public static string For(StroopLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var sentences = new List<string>
        {
            string.Format(culture, AppResources.StroopBriefingGoalFormat, level.TrialCount),
            string.Format(culture, AppResources.StroopBriefingTimeFormat, level.ResponseWindow.TotalSeconds.ToString("0.##", culture))
        };
        if (level.HasVaryingLights)
        {
            sentences.Add(AppResources.StroopBriefingVaryingLights);
        }

        if (level.ShufflesButtons)
        {
            sentences.Add(AppResources.StroopBriefingShuffled);
        }

        return LevelBriefing.WithDifficultyNotice(string.Join(' ', sentences), StroopLevelCatalog.IsDifficultyJump(level.Level));
    }

    /// <summary>Gets the German name of a color, e.g. "Rot".</summary>
    /// <param name="color">The color.</param>
    public static string NameOf(StroopColor color) => color switch
    {
        StroopColor.Red => AppResources.StroopColorRed,
        StroopColor.Blue => AppResources.StroopColorBlue,
        StroopColor.Green => AppResources.StroopColorGreen,
        StroopColor.Yellow => AppResources.StroopColorYellow,
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown color.")
    };
}
