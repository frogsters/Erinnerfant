using System.Globalization;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Proactive;

/// <summary>German texts, icons and routes of the gentle impulses (issue #37).</summary>
public static class EngagementTexts
{
    /// <summary>Builds the invitation to <paramref name="activity"/>.</summary>
    public static EngagementInvitation CreateInvitation(EngagementActivity activity, EngagementSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return activity switch
        {
            EngagementActivity.ContinueGame => new(activity, AppResources.EngagementContinueGame, Routes.Games),
            EngagementActivity.OpenList => new(
                activity,
                string.Format(CultureInfo.CurrentCulture, AppResources.EngagementOpenListFormat, snapshot.OpenListTitle),
                Routes.Lists),
            EngagementActivity.PlayGame => new(activity, AppResources.EngagementPlayGame, Routes.Games),
            EngagementActivity.CallSomeone => new(activity, AppResources.EngagementCallSomeone, Routes.CallLog),
            _ => new(activity, AppResources.EngagementWalk, null)
        };
    }

    /// <summary>Gets the title of the check-in card of a slot.</summary>
    public static string GetCheckInTitle(CheckInSlot slot) => slot switch
    {
        CheckInSlot.Morning => AppResources.CheckInMorningTitle,
        CheckInSlot.Afternoon => AppResources.CheckInAfternoonTitle,
        _ => AppResources.CheckInEveningTitle
    };

    /// <summary>Gets the icon of an activity.</summary>
    public static string GetGlyph(EngagementActivity activity) => activity switch
    {
        EngagementActivity.ContinueGame or EngagementActivity.PlayGame => Icons.Games,
        EngagementActivity.OpenList => Icons.Lists,
        EngagementActivity.CallSomeone => Icons.Call,
        _ => Icons.Walk
    };
}
