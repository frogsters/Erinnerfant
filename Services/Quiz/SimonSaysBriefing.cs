using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The short level briefing of "Klangfolge" (issues #26, #46), shown in large type and read aloud at every level start,
/// so the game needs no reading: listen, then tap the same pads in the same order.
/// </summary>
public static class SimonSaysBriefing
{
    /// <summary>Gets the briefing of a level.</summary>
    /// <param name="level">The level.</param>
    public static string For(SimonSaysLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var culture = CultureInfo.CurrentCulture;
        var goal = level.SequenceLength == 1
            ? AppResources.SimonSaysBriefingGoalSingle
            : string.Format(culture, AppResources.SimonSaysBriefingGoalFormat, level.SequenceLength);
        var briefing = string.Join(
            ' ',
            goal,
            string.Format(culture, AppResources.SimonSaysBriefingRoundFormat, SimonSaysLevel.SequencesPerRound),
            AppResources.SimonSaysBriefingRetry);
        return LevelBriefing.WithDifficultyNotice(briefing, SimonSaysLevelCatalog.IsDifficultyJump(level.Level));
    }

    /// <summary>Gets the German name of a pad, e.g. "Rot".</summary>
    /// <param name="pad">The pad.</param>
    public static string NameOf(SimonPad pad) => pad switch
    {
        SimonPad.Red => AppResources.StroopColorRed,
        SimonPad.Blue => AppResources.StroopColorBlue,
        SimonPad.Yellow => AppResources.StroopColorYellow,
        SimonPad.Green => AppResources.StroopColorGreen,
        _ => throw new ArgumentOutOfRangeException(nameof(pad), pad, "Unknown pad.")
    };

    /// <summary>Gets the German description of the tone of a pad, e.g. "tiefer Ton".</summary>
    /// <param name="pad">The pad.</param>
    public static string ToneOf(SimonPad pad) => pad switch
    {
        SimonPad.Red => AppResources.SimonSaysToneLow,
        SimonPad.Blue => AppResources.SimonSaysToneMiddleLow,
        SimonPad.Yellow => AppResources.SimonSaysToneMiddleHigh,
        SimonPad.Green => AppResources.SimonSaysToneHigh,
        _ => throw new ArgumentOutOfRangeException(nameof(pad), pad, "Unknown pad.")
    };
}
