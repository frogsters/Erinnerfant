using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing of "Blitzschnell" (issues #26, #47), shown in large type and read aloud at every level start:
/// the rule, the number of fields and the time per field, plus the new difficulty of the level.
/// </summary>
public static class ReactionTestBriefing
{
    /// <summary>Gets the briefing of a level.</summary>
    /// <param name="level">The level.</param>
    public static string For(ReactionTestLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var sentences = new List<string>
        {
            string.Format(culture, AppResources.ReactionTestBriefingGoalFormat, level.TrialCount),
            string.Format(culture, AppResources.ReactionTestBriefingTimeFormat, level.ResponseWindow.TotalSeconds.ToString("0.##", culture))
        };
        if (level.MovesTarget)
        {
            sentences.Add(AppResources.ReactionTestBriefingMoving);
        }

        if (level.HasDistractors)
        {
            sentences.Add(AppResources.ReactionTestBriefingDistractors);
        }

        return LevelBriefing.WithDifficultyNotice(string.Join(' ', sentences), ReactionTestLevelCatalog.IsDifficultyJump(level.Level));
    }
}
