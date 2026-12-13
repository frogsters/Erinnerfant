using System.Globalization;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.ViewModels;

/// <summary>Friendly German texts and icons of the elephant and its feed overview (issue #31).</summary>
public static class DashboardTamagotchiPresentation
{
    /// <summary>Gets the short name of a mood, e.g. "Glücklich".</summary>
    public static string GetMoodTitle(TamagotchiMood mood) => mood switch
    {
        TamagotchiMood.Overjoyed => AppResources.TamagotchiMoodOverjoyed,
        TamagotchiMood.Happy => AppResources.TamagotchiMoodHappy,
        TamagotchiMood.Sad => AppResources.TamagotchiMoodSad,
        _ => AppResources.TamagotchiMoodAngry
    };

    /// <summary>Gets the status line of a mood.</summary>
    public static string GetStatusText(TamagotchiMood mood) => mood switch
    {
        TamagotchiMood.Overjoyed => AppResources.TamagotchiStatusOverjoyed,
        TamagotchiMood.Happy => AppResources.TamagotchiStatusHappy,
        TamagotchiMood.Sad => AppResources.TamagotchiStatusSad,
        _ => AppResources.TamagotchiStatusAngry
    };

    /// <summary>Gets the encouraging line of a mood.</summary>
    public static string GetEncouragement(TamagotchiMood mood) => mood switch
    {
        TamagotchiMood.Overjoyed => AppResources.TamagotchiEncouragementOverjoyed,
        TamagotchiMood.Happy => AppResources.TamagotchiEncouragementHappy,
        TamagotchiMood.Sad => AppResources.TamagotchiEncouragementSad,
        _ => AppResources.TamagotchiEncouragementAngry
    };

    /// <summary>Gets the introduction of the feed overview, naming the window in hours.</summary>
    public static string GetFeedIntro(TimeSpan window) =>
        string.Format(CultureInfo.CurrentCulture, AppResources.TamagotchiFeedIntroFormat, (int)Math.Round(window.TotalHours));

    /// <summary>Gets the text read by screen readers for the elephant.</summary>
    public static string GetAccessibleText(TamagotchiStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return string.Format(CultureInfo.CurrentCulture, AppResources.TamagotchiMascotAccessibleFormat, GetMoodTitle(status.Mood), GetStatusText(status.Mood));
    }

    /// <summary>Gets the lines of the feed overview, one per activity.</summary>
    public static IReadOnlyList<DashboardTamagotchiFeedItem> GetFeedItems(TamagotchiStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return status.Categories.Select(CreateItem).ToList();
    }

    private static DashboardTamagotchiFeedItem CreateItem(TamagotchiCategoryStatus category)
    {
        var (glyph, title, format) = category.Category switch
        {
            TamagotchiCategory.Calls => (Icons.Call, AppResources.TamagotchiCategoryCalls, AppResources.TamagotchiCallsFormat),
            TamagotchiCategory.Places => (Icons.Place, AppResources.TamagotchiCategoryPlaces, AppResources.TamagotchiPlacesFormat),
            TamagotchiCategory.Diary => (Icons.Diary, AppResources.TamagotchiCategoryDiary, AppResources.TamagotchiDiaryFormat),
            _ => (Icons.Games, AppResources.TamagotchiCategoryGames, AppResources.TamagotchiGamesFormat)
        };

        var value = category.IsAvailable
            ? string.Format(CultureInfo.CurrentCulture, format, Math.Floor(category.Amount), category.Target)
            : AppResources.TamagotchiCategoryOff;
        return new DashboardTamagotchiFeedItem(glyph, title, value, category.IsFed, category.IsAvailable, category.IsAvailable ? category.Fill : 0);
    }

    /// <summary>Gets an invitation as a visitor says it (issue #37), or the elephant without visitors.</summary>
    public static string GetInvitationText(SocialVisitorKind? visitor, string suggestion)
    {
        var name = visitor switch
        {
            SocialVisitorKind.Bird => AppResources.VisitorBird,
            SocialVisitorKind.Hedgehog => AppResources.VisitorHedgehog,
            SocialVisitorKind.Meerkat => AppResources.VisitorMeerkat,
            SocialVisitorKind.Fennec => AppResources.VisitorFennec,
            _ => AppResources.VisitorElephant
        };
        return string.Format(CultureInfo.CurrentCulture, AppResources.TamagotchiInvitationFormat, name, suggestion);
    }
}
