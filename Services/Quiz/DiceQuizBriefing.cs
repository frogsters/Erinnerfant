using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short, read-aloud level briefing and the core question of the "Durchgerüttelt" (issues #26, #35).
/// </summary>
public static class DiceQuizBriefing
{
    /// <summary>Gets the briefing of a level and mode.</summary>
    public static string For(DiceQuizLevel level, DiceQuizMode mode)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var count = mode == DiceQuizMode.Numbers ? level.ItemCount + 1 : level.ItemCount;
        var what = mode switch
        {
            DiceQuizMode.Dice => count == 1 ? AppResources.DiceQuizWhatDiceOne : string.Format(culture, AppResources.DiceQuizWhatDiceFormat, count),
            DiceQuizMode.Symbols => string.Format(culture, AppResources.DiceQuizWhatSymbolsFormat, count),
            DiceQuizMode.Colors => string.Format(culture, AppResources.DiceQuizWhatColorsFormat, count),
            DiceQuizMode.Numbers => string.Format(culture, AppResources.DiceQuizWhatNumbersFormat, count),
            DiceQuizMode.Words => string.Format(culture, AppResources.DiceQuizWhatWordsFormat, count),
            _ => string.Format(culture, AppResources.DiceQuizWhatSoundsFormat, count)
        };
        var briefing = string.Join(' ', what, string.Format(culture, AppResources.DiceQuizBriefingQuestionsFormat, level.DistractorCount), AppResources.DiceQuizBriefingRecall);

        // A clear difficulty jump gets a short notice in front, ending with a colon so it adds no sentence.
        return LevelBriefing.WithDifficultyNotice(briefing, DiceQuizLevelCatalog.IsDifficultyJump(level.Level));
    }

    /// <summary>Gets the core question of a mode.</summary>
    public static string RecallQuestion(DiceQuizMode mode, int count) => mode switch
    {
        DiceQuizMode.Dice => count == 1 ? AppResources.DiceQuizRecallDiceOne : AppResources.DiceQuizRecallDiceMany,
        DiceQuizMode.Symbols => AppResources.DiceQuizRecallSymbols,
        DiceQuizMode.Colors => AppResources.DiceQuizRecallColors,
        DiceQuizMode.Numbers => AppResources.DiceQuizRecallNumbers,
        DiceQuizMode.Words => AppResources.DiceQuizRecallWords,
        _ => AppResources.DiceQuizRecallSounds
    };
}
