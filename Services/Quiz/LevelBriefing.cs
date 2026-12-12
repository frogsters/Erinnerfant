using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The friendly notice woven into the level briefing (issues #26, #36) when a level is clearly harder than the one
/// before it, in all three games.
/// </summary>
public static class LevelBriefing
{
    /// <summary>
    /// Puts the difficulty-jump notice in front of <paramref name="briefing"/> when <paramref name="isDifficultyJump"/>
    /// is set; the notice ends with a colon, so the briefing keeps its number of sentences.
    /// </summary>
    public static string WithDifficultyNotice(string briefing, bool isDifficultyJump) =>
        isDifficultyJump ? AppResources.LevelBriefingHarderNotice + " " + briefing : briefing;
}
