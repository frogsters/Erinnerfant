using Erinnerfant.Resources;
using Erinnerfant.Services.Links;

namespace Erinnerfant.Services.Settings;

/// <summary>Identifiers of the settings groups that still have their own page (issues #74, #126).</summary>
public static class SettingsGroups
{
    /// <summary>Start page and appearance; the only group with more than one area since issue #126.</summary>
    public const string StartAndAppearance = "start";

    /// <summary>Query key carrying the group identifier to the group page.</summary>
    public const string QueryKey = "group";
}

/// <summary>Identifiers of the thematic cards of the admin settings overview (issue #126).</summary>
public static class SettingsSections
{
    /// <summary>Person and start page.</summary>
    public const string PersonAndStart = "person";

    /// <summary>Everyday life and contents.</summary>
    public const string Everyday = "everyday";

    /// <summary>Evaluations of games and training.</summary>
    public const string Evaluations = "evaluations";

    /// <summary>Security and device.</summary>
    public const string Security = "security";

    /// <summary>Setup and test.</summary>
    public const string SetupAndTest = "setup";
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

/// <summary>One group of the admin settings.</summary>
/// <param name="Id">Group identifier, see <see cref="SettingsGroups"/>.</param>
/// <param name="TitleKey">Resource name of the group title.</param>
/// <param name="Glyph">Icon glyph from <see cref="Icons"/>.</param>
/// <param name="Areas">Existing settings areas of the group, in display order.</param>
public sealed record SettingsGroupDefinition(string Id, string TitleKey, string Glyph, IReadOnlyList<SettingsAreaDefinition> Areas);

/// <summary>One row of a thematic settings card: either an existing area opened directly or a group.</summary>
public abstract record SettingsSectionItem;

/// <summary>A row that opens one existing settings area directly.</summary>
/// <param name="Area">The area to open.</param>
public sealed record SettingsAreaItem(SettingsAreaDefinition Area) : SettingsSectionItem;

/// <summary>
/// A row that opens a group page; if only one area of the group is available, it opens that area directly instead, so
/// no group page with a single row appears (issue #126).
/// </summary>
/// <param name="Group">The group.</param>
public sealed record SettingsGroupItem(SettingsGroupDefinition Group) : SettingsSectionItem;

/// <summary>
/// A row that shows a public web document, such as the privacy policy, on the in-app document page instead of opening a
/// settings page (issue #145).
/// </summary>
/// <param name="Document">The HTTP(S) document to show.</param>
/// <param name="TitleKey">Resource name of the row title, also used as the document page title.</param>
/// <param name="DescriptionKey">Resource name of the short description.</param>
/// <param name="Glyph">Icon glyph from <see cref="Icons"/>.</param>
public sealed record SettingsDocumentItem(Uri Document, string TitleKey, string DescriptionKey, string Glyph) : SettingsSectionItem;

/// <summary>One thematic card of the admin settings overview.</summary>
/// <param name="Id">Section identifier, see <see cref="SettingsSections"/>.</param>
/// <param name="TitleKey">Resource name of the section header.</param>
/// <param name="Items">Rows of the card, in display order.</param>
public sealed record SettingsSectionDefinition(string Id, string TitleKey, IReadOnlyList<SettingsSectionItem> Items);

/// <summary>
/// The admin settings in the One UI style. Since issue #126 the overview shows five separate thematic cards (person and
/// start page, everyday life and contents, evaluations, security and device, setup and test). Every existing settings
/// area belongs to exactly one card and opens directly, except <em>Startseite &amp; Darstellung</em>, whose two areas
/// keep their own group page. The profile, the feature switches, the setup assistant and the demo area therefore no
/// longer pass through a group page with a single row.
/// </summary>
public static class SettingsGroupCatalog
{
    private static readonly SettingsAreaDefinition Profile =
        new(Routes.AdminProfile, "SettingsTileProfile", "SettingsTileProfileHint", Icons.Person);

    private static readonly SettingsAreaDefinition Features =
        new(Routes.FeatureSettings, "SettingsTileFeatures", "SettingsTileFeaturesHint", Icons.Features);

    private static readonly SettingsAreaDefinition GameMetrics = new(
        Routes.AdminDashboard,
        "SettingsTileGameMetrics",
        "SettingsTileGameMetricsHint",
        Icons.Games,
        AdminMetricsSections.Query(AdminMetricsSections.Games));

    private static readonly SettingsAreaDefinition TrainingMetrics = new(
        Routes.AdminDashboard,
        "SettingsTileTrainingMetrics",
        "SettingsTileTrainingMetricsHint",
        Icons.Metrics,
        AdminMetricsSections.Query(AdminMetricsSections.Training));

    private static readonly SettingsAreaDefinition Setup =
        new(Routes.Setup, "SettingsTileSetup", "SettingsTileSetupHint", Icons.Setup);

    private static readonly SettingsAreaDefinition CapabilityAssessment = new(
        Routes.Setup,
        "SettingsTileCapabilities",
        "SettingsTileCapabilitiesHint",
        Icons.Visibility,
        new Dictionary<string, object> { ["mode"] = "capabilities" });

    private static readonly SettingsAreaDefinition Demo =
        new(Routes.DemoSettings, "SettingsTileDemo", "SettingsTileDemoHint", Icons.PlayCircle);

    /// <summary>Gets the groups that have their own page, in display order.</summary>
    public static IReadOnlyList<SettingsGroupDefinition> Groups { get; } =
    [
        new(SettingsGroups.StartAndAppearance, "SettingsGroupStart", Icons.Home,
        [
            new(Routes.AppearanceSettings, "SettingsTileAppearance", "SettingsTileAppearanceHint", Icons.Settings),
            new(Routes.DashboardWidgetSettings, "SettingsTileDashboard", "SettingsTileDashboardHint", Icons.Home),
        ]),
    ];

    /// <summary>Gets the thematic cards of the overview in display order.</summary>
    public static IReadOnlyList<SettingsSectionDefinition> Sections { get; } =
    [
        new(SettingsSections.PersonAndStart, "SettingsSectionPerson", 
        [
            new SettingsAreaItem(Profile),
            new SettingsGroupItem(Groups[0]),
            new SettingsAreaItem(Features),
        ]),
        new(SettingsSections.Everyday, "SettingsSectionEveryday",
        [
            new SettingsAreaItem(new(Routes.Contacts, "SettingsTileContacts", "SettingsTileContactsHint", Icons.Contacts)),
            new SettingsAreaItem(new(Routes.Places, "SettingsTilePlaces", "SettingsTilePlacesHint", Icons.Place)),
            new SettingsAreaItem(new(Routes.PhotoSettings, "SettingsTilePhotos", "SettingsTilePhotosHint", Icons.PhotoLibrary)),
            new SettingsAreaItem(new(Routes.NewsSettings, "SettingsTileNews", "SettingsTileNewsHint", Icons.RssFeed)),
            new SettingsAreaItem(new(Routes.QuickLaunchSettings, "SettingsTileQuickLaunch", "SettingsTileQuickLaunchHint", Icons.Apps)),
            new SettingsAreaItem(new(Routes.ProactiveSettings, "SettingsTileProactive", "SettingsTileProactiveHint", Icons.Notifications)),
        ]),
        new(SettingsSections.Evaluations, "SettingsSectionEvaluations",
        [
            new SettingsAreaItem(GameMetrics),
            new SettingsAreaItem(TrainingMetrics),
        ]),
        new(SettingsSections.Security, "SettingsSectionSecurity",
        [
            new SettingsAreaItem(new(Routes.SecuritySettings, "SettingsTileSecurity", "SettingsTileSecurityHint", Icons.Security)),
            new SettingsAreaItem(new(Routes.EmergencySettings, "SettingsTileEmergency", "SettingsTileEmergencyHint", Icons.Emergency)),
            new SettingsAreaItem(new(Routes.KioskSettings, "SettingsTileKiosk", "SettingsTileKioskHint", Icons.Kiosk)),
            new SettingsAreaItem(new(Routes.PermissionsSettings, "SettingsTilePermissions", "SettingsTilePermissionsHint", Icons.Security)),
        ]),
        new(SettingsSections.SetupAndTest, "SettingsSectionSetup",
        [
            new SettingsAreaItem(Setup),
            new SettingsAreaItem(CapabilityAssessment),
            new SettingsAreaItem(Demo),
            new SettingsDocumentItem(
                AppLinks.PrivacyPolicy,
                "NavPrivacyPolicy",
                "SettingsTilePrivacyHint",
                Icons.Security),
        ]),
    ];

    /// <summary>Gets every existing settings area reachable from the overview, once per row and metrics section.</summary>
    public static IEnumerable<SettingsAreaDefinition> AllAreas =>
        Sections.SelectMany(s => s.Items).SelectMany(item => item switch
        {
            SettingsAreaItem area => [area.Area],
            SettingsGroupItem group => group.Group.Areas,
            _ => [],
        });

    /// <summary>Finds the group with <paramref name="id"/>, or <see langword="null"/>.</summary>
    public static SettingsGroupDefinition? Find(string? id) =>
        Groups.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.Ordinal));
}
