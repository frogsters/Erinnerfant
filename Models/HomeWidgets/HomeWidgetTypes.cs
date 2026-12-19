namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Stable type keys for every built-in start-page widget (issue #149).
/// </summary>
public static class HomeWidgetTypes
{
    /// <summary>Large clock with weekday and date.</summary>
    public const string ClockTimeDate = "clock.timeDate";

    /// <summary>Next active alarm with remaining time.</summary>
    public const string ClockNextAlarm = "clock.nextAlarm";

    /// <summary>Current weather tile.</summary>
    public const string WeatherCurrent = "weather.current";

    /// <summary>Favorite contacts section with caregiver-configurable order (issue #96).</summary>
    public const string ContactsFavorites = "contacts.favorites";

    /// <summary>Last 1 to 3 calls (missed, incoming, outgoing).</summary>
    public const string PhoneRecentCalls = "phone.recentCalls";

    /// <summary>Large tile opening the phone dialer.</summary>
    public const string PhoneDial = "phone.dial";

    /// <summary>Summary and first open tasks.</summary>
    public const string TasksOpen = "tasks.open";

    /// <summary>Latest diary entries of today.</summary>
    public const string DiaryRecent = "diary.recent";

    /// <summary>Upcoming appointments list.</summary>
    public const string AppointmentsUpcoming = "appointments.upcoming";

    /// <summary>Single next upcoming appointment, large.</summary>
    public const string AppointmentsNext = "appointments.next";

    /// <summary>Open lists section with quick check-off.</summary>
    public const string ListsOpen = "lists.open";

    /// <summary>A single caregiver-selected list.</summary>
    public const string ListsSingle = "lists.single";

    /// <summary>Saved places tiles.</summary>
    public const string PlacesMyPlaces = "places.myPlaces";

    /// <summary>Rotating memory photos from widget-enabled galleries.</summary>
    public const string GalleriesRotatingPhotos = "galleries.rotatingPhotos";

    /// <summary>Single caregiver-selected gallery card.</summary>
    public const string GalleriesSingle = "galleries.single";

    /// <summary>Continue an open game when one exists.</summary>
    public const string GamesContinue = "games.continue";

    /// <summary>Launch a chosen game or a random game.</summary>
    public const string GamesLaunch = "games.launch";

    /// <summary>Overview of 2 to 4 games as tiles.</summary>
    public const string GamesOverview = "games.overview";

    /// <summary>Latest headlines from enabled news sources.</summary>
    public const string NewsHeadlines = "news.headlines";

    /// <summary>Quick-launch external apps (hidden in pinned kiosk mode).</summary>
    public const string AppsQuickLaunch = "apps.quickLaunch";

    /// <summary>Simple internal-app icon widget replacing launcher app icons in kiosk mode.</summary>
    public const string IconApp = "icon.app";

    /// <summary>Pure app-icon section combining internal Erinnerfant apps and custom URL shortcuts (issue #160).</summary>
    public const string ShortcutsAppIcons = "shortcuts.appIcons";
}
