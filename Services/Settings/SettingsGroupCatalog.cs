using Erinnerfant.Resources;

namespace Erinnerfant.Services.Settings;

/// <summary>Identifiers of the settings groups of the admin overview (issue #74).</summary>
public static class SettingsGroups
{
    /// <summary>Start page and appearance.</summary>
    public const string StartAndAppearance = "start";

    /// <summary>Contents and everyday life.</summary>
    public const string Contents = "contents";

    /// <summary>Games and training.</summary>
    public const string Games = "games";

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
public sealed record SettingsAreaDefinition(string Route, string TitleKey, string DescriptionKey, string Glyph);

/// <summary>One group of the admin settings overview.</summary>
/// <param name="Id">Group identifier, see <see cref="SettingsGroups"/>.</param>
/// <param name="TitleKey">Resource name of the group title.</param>
/// <param name="Glyph">Icon glyph from <see cref="Icons"/>.</param>
/// <param name="Areas">Existing settings areas of the group, in display order.</param>
public sealed record SettingsGroupDefinition(string Id, string TitleKey, string Glyph, IReadOnlyList<SettingsAreaDefinition> Areas);

/// <summary>
/// The groups of the admin settings in the One UI style (issue #74): every existing settings area belongs to exactly
/// one group, and a group opens its areas on its own page.
/// </summary>
public static class SettingsGroupCatalog
{
    /// <summary>Gets all groups in display order.</summary>
    public static IReadOnlyList<SettingsGroupDefinition> Groups { get; } =
    [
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
            new(Routes.FeatureSettings, "SettingsTileFeatures", "SettingsTileFeaturesHint", Icons.Features),
        ]),
        new(SettingsGroups.Games, "SettingsGroupGames", Icons.Metrics,
        [
            new(Routes.AdminDashboard, "SettingsTileMetrics", "SettingsTileMetricsHint", Icons.Metrics),
        ]),
        new(SettingsGroups.Security, "SettingsGroupSecurity", Icons.Security,
        [
            new(Routes.SecuritySettings, "SettingsTileSecurity", "SettingsTileSecurityHint", Icons.Security),
            new(Routes.EmergencySettings, "SettingsTileEmergency", "SettingsTileEmergencyHint", Icons.Emergency),
            new(Routes.KioskSettings, "SettingsTileKiosk", "SettingsTileKioskHint", Icons.Kiosk),
            new(Routes.Setup, "SettingsTileSetup", "SettingsTileSetupHint", Icons.Setup),
        ]),
        new(SettingsGroups.Demo, "SettingsGroupDemo", Icons.PlayCircle,
        [
            new(Routes.DemoSettings, "SettingsTileDemo", "SettingsTileDemoHint", Icons.PlayCircle),
        ]),
    ];

    /// <summary>Finds the group with <paramref name="id"/>, or <see langword="null"/>.</summary>
    public static SettingsGroupDefinition? Find(string? id) =>
        Groups.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.Ordinal));
}
