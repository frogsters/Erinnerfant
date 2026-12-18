namespace Erinnerfant.Services.Security;

/// <summary>
/// Routes of the admin tier, which are hidden and blocked while the admin tier is locked.
/// </summary>
public static class AdminRoutes
{
    private static readonly HashSet<string> Protected = new(StringComparer.Ordinal)
    {
        Routes.Settings,
        Routes.SettingsGroup,
        Routes.AppearanceSettings,
        Routes.DashboardWidgetSettings,
        Routes.KioskSettings,
        Routes.PermissionsSettings,
        Routes.QuickLaunchSettings,
        Routes.PhotoSettings,
        Routes.GalleryManagement,
        Routes.GalleryEdit,
        Routes.AdminDashboard,
        Routes.AdminProfile,
        Routes.Setup,
        Routes.SecuritySettings,
        Routes.PersonEdit,
        Routes.EmergencySettings,
        Routes.FeatureSettings,
        Routes.NewsSettings,
        Routes.Places,
        Routes.PlaceEdit,
        Routes.VehicleEdit,
        Routes.Contacts,
        Routes.ContactEdit,
        Routes.ProactiveSettings,
        Routes.DemoSettings,
        Routes.ScoringRecords
    };

    /// <summary>Gets every route of the admin tier; all of them are settings pages.</summary>
    public static IReadOnlyCollection<string> All => Protected;

    /// <summary>Gets a value indicating whether <paramref name="route"/> belongs to the admin tier.</summary>
    /// <param name="route">A single route name, see <see cref="Routes"/>.</param>
    public static bool Contains(string route) => Protected.Contains(route);

    /// <summary>
    /// Gets a value indicating whether a Shell location such as <c>//SecuritySettingsPage/PersonEditPage?personId=…</c>
    /// contains an admin route in any segment.
    /// </summary>
    public static bool RequiresAdmin(string? location)
    {
        if (string.IsNullOrEmpty(location))
        {
            return false;
        }

        var path = location.Split('?', 2)[0];
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries).Any(Protected.Contains);
    }
}
