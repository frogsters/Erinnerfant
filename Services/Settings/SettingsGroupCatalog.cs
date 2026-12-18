using Erinnerfant.Resources;

namespace Erinnerfant.Services.Settings;

/// <summary>Identifiers of the settings groups of the admin overview (issue #74).</summary>
public static class SettingsGroups
{
    /// <summary>Start page and appearance.</summary>
    public const string StartAndAppearance = "start";

    /// <summary>Contents and everyday life.</summary>
    public const string Contents = "contents";

    /// <summary>Profile information, shown as the first group like the profile card of One UI (issue #83).</summary>
    public const string Profile = "profile";

    /// <summary>Game metrics.</summary>
    public const string Games = "games";

    /// <summary>Training metrics.</summary>
    public const string Training = "training";

    /// <summary>Security and system.</summary>
    public const string Security = "security";

    /// <summary>Developer and demo.</summary>
    public const string Demo = "demo";

    /// <summary>Query key carrying the group identifier to the group page.</summary>
    public const string QueryKey = "group";
}

/// <summary>One existing settings area that a group lists.</summary>
/// <param name="Route">Route of the existing settings page, see <see cref="Routes"/>.</param>
/// <param name="TitleKey">Resource name of the area title.</param>
/// <param name="DescriptionKey">Resource name of the short description.</param>
/// <param name="Glyph">Icon glyph from <see cref="Icons"/>.</param>
/// <param name="Query">Optional navigation parameters handed to the page, e.g. the metrics section (issue #83).</param>
public sealed record SettingsAreaDefinition(
    string Route,
    string TitleKey,
    string DescriptionKey,
    string Glyph,
    IReadOnlyDictionary<string, object>? Query = null);

/// <summary>One group of the admin settings overview.</summary>
/// <param name="Id">Group identifier, see <see cref="SettingsGroups"/>.</param>
/// <param name="TitleKey">Resource name of the group title.</param>
/// <param name="Glyph">Icon glyph from <see cref="Icons"/>.</param>
/// <param name="Areas">Existing settings areas of the group, in display order.</param>
public sealed record SettingsGroupDefinition(string Id, string TitleKey, string Glyph, IReadOnlyList<SettingsAreaDefinition> Areas);

/// <summary>
/// The groups of the admin settings in the One UI style (issue #74): every existing settings area belongs to exactly
/// one group, and a group opens its areas on its own page. Since issue #83 the profile information forms the first
/// group and the metrics are split into a games group and a training group, both opening the key figure page with
/// their section.
/// </summary>
public static class SettingsGroupCatalog
{
    /// <summary>Gets all groups in display order.</summary>
    public static IReadOnlyList<SettingsGroupDefinition> Groups { get; } =
    [
        new(SettingsGroups.Profile, "SettingsGroupProfile", Icons.Person,
        [
            new(Routes.AdminProfile, "SettingsTileProfile", "SettingsTileProfileHint", Icons.Person),
        ]),
        new(SettingsGroups.StartAndAppearance, "SettingsGroupStart", Icons.Home,
        [
            new(Routes.AppearanceSettings, "SettingsTileAppearance", "SettingsTileAppearanceHint", Icons.Settings),
            new(Routes.DashboardWidgetSettings, "SettingsTileDashboard", "SettingsTileDashboardHint", Icons.Home),
        ]),
        new(SettingsGroups.Contents, "SettingsGroupContents", Icons.Contacts,
        [
            new(Routes.Contacts, "SettingsTileContacts", "SettingsTileContactsHint", Icons.Contacts),
            new(Routes.Places, "SettingsTilePlaces", "SettingsTilePlacesHint", Icons.Place),
            new(Routes.QuickLaunchSettings, "SettingsTileQuickLaunch", "SettingsTileQuickLaunchHint", Icons.Apps),
            new(Routes.PhotoSettings, "SettingsTilePhotos", "SettingsTilePhotosHint", Icons.PhotoLibrary),
            new(Routes.ProactiveSettings, "SettingsTileProactive", "SettingsTileProactiveHint", Icons.Notifications),
            new(Routes.NewsSettings, "SettingsTileNews", "SettingsTileNewsHint", Icons.RssFeed),
            new(Routes.FeatureSettings, "SettingsTileFeatures", "SettingsTileFeaturesHint", Icons.Features),
        ]),
        new(SettingsGroups.Games, "SettingsGroupGames", Icons.Games,
        [
            new(
                Routes.AdminDashboard,
                "SettingsTileGameMetrics",
                "SettingsTileGameMetricsHint",
                Icons.Games,
                AdminMetricsSections.Query(AdminMetricsSections.Games)),
        ]),
        new(SettingsGroups.Training, "SettingsGroupTraining", Icons.Metrics,
        [
            new(
                Routes.AdminDashboard,
                "SettingsTileTrainingMetrics",
                "SettingsTileTrainingMetricsHint",
                Icons.Metrics,
                AdminMetricsSections.Query(AdminMetricsSections.Training)),
        ]),
        new(SettingsGroups.Security, "SettingsGroupSecurity", Icons.Security,
        [
            new(Routes.SecuritySettings, "SettingsTileSecurity", "SettingsTileSecurityHint", Icons.Security),
            new(Routes.EmergencySettings, "SettingsTileEmergency", "SettingsTileEmergencyHint", Icons.Emergency),
            new(Routes.KioskSettings, "SettingsTileKiosk", "SettingsTileKioskHint", Icons.Kiosk),
            new(Routes.PermissionsSettings, "SettingsTilePermissions", "SettingsTilePermissionsHint", Icons.Security),
        ]),
        new(SettingsGroups.Demo, "SettingsGroupDemo", Icons.PlayCircle,
        [
            new(Routes.DemoSettings, "SettingsTileDemo", "SettingsTileDemoHint", Icons.PlayCircle),
        ]),
    ];

    /// <summary>
    /// Gets the areas of the own section below the groups (issue #117); for now only the entry starting the whole setup
    /// assistant again.
    /// </summary>
    public static IReadOnlyList<SettingsAreaDefinition> SetupSection { get; } =
    [
        new(Routes.Setup, "SettingsTileSetup", "SettingsTileSetupHint", Icons.Setup),
    ];

    /// <summary>Finds the group with <paramref name="id"/>, or <see langword="null"/>.</summary>
    public static SettingsGroupDefinition? Find(string? id) =>
        Groups.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.Ordinal));
}
