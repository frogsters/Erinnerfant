using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Target internal app launched by an icon widget (<see cref="Models.HomeWidgets.HomeWidgetTypes.IconApp"/>),
/// serving as a large app-icon replacement in kiosk mode (issue #149).
/// </summary>
/// <param name="Key">Stable key stored in <see cref="Models.HomeWidgets.IconWidgetConfig.TargetAppKey"/>.</param>
/// <param name="Label">Localized German tile label.</param>
/// <param name="Glyph">Material Icons glyph.</param>
/// <param name="Route">Shell route opened on tap.</param>
/// <param name="RequiredFeature">Optional feature flag name.</param>
public sealed record HomeWidgetIconTarget(
    string Key,
    string Label,
    string Glyph,
    string Route,
    string? RequiredFeature = null);

/// <summary>
/// Catalog of internal apps that can be placed as simple icon widgets on the start page (issue #149).
/// </summary>
public static class HomeWidgetIconCatalog
{
    /// <summary>Gets all available internal app targets for icon widgets.</summary>
    public static IReadOnlyList<HomeWidgetIconTarget> All { get; } =
    [
        new("phone", AppResources.HomeWidgetIconPhone, Icons.Call, Routes.PhoneTab),
        new("contacts", AppResources.HomeWidgetIconContacts, Icons.Contacts, Routes.ContactsTab, FeatureNames.Contacts),
        new("clock", AppResources.HomeWidgetIconClock, Icons.Timer, Routes.Clock),
        new("diary", AppResources.HomeWidgetIconDiary, Icons.Diary, Routes.Diary, FeatureNames.Diary),
        new("tasks", AppResources.HomeWidgetIconTasks, Icons.Tasks, Routes.Tasks),
        new("appointments", AppResources.HomeWidgetIconAppointments, Icons.Appointments, Routes.Appointments, FeatureNames.Appointments),
        new("lists", AppResources.HomeWidgetIconLists, Icons.Lists, Routes.Lists, FeatureNames.Lists),
        new("places", AppResources.HomeWidgetIconPlaces, Icons.Place, Routes.PlacesOverview, FeatureNames.Places),
        new("galleries", AppResources.HomeWidgetIconGalleries, Icons.PhotoLibrary, Routes.Galleries),
        new("games", AppResources.HomeWidgetIconGames, Icons.Games, Routes.Games, FeatureNames.Games),
        new("news", AppResources.HomeWidgetIconNews, Icons.RssFeed, Routes.News),
        new("note", AppResources.HomeWidgetIconNote, Icons.LogEvent, Routes.LogEvent, FeatureNames.DailyLog),
    ];

    /// <summary>Finds the icon target for <paramref name="key"/>, falling back to the phone icon.</summary>
    public static HomeWidgetIconTarget FindOrDefault(string? key) =>
        All.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}
