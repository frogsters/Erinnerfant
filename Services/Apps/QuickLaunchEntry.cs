using Erinnerfant.Models;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// One configured quick-launch app (issue #38) matched against the installed apps.
/// </summary>
/// <param name="PackageName">Configured package name.</param>
/// <param name="App">The installed app, or <c>null</c> if it was uninstalled meanwhile.</param>
public sealed record QuickLaunchEntry(string PackageName, InstalledAppInfo? App)
{
    /// <summary>Gets a value indicating whether the app is still installed.</summary>
    public bool IsInstalled => App is not null;

    /// <summary>Matches the configured packages, in their order, against the installed apps.</summary>
    public static IReadOnlyList<QuickLaunchEntry> Resolve(IEnumerable<string> configured, IEnumerable<InstalledAppInfo> installed)
    {
        ArgumentNullException.ThrowIfNull(configured);
        ArgumentNullException.ThrowIfNull(installed);

        var byPackage = new Dictionary<string, InstalledAppInfo>(StringComparer.Ordinal);
        foreach (var app in installed)
        {
            byPackage.TryAdd(app.PackageName, app);
        }

        return configured
            .Distinct(StringComparer.Ordinal)
            .Select(package => new QuickLaunchEntry(package, byPackage.GetValueOrDefault(package)))
            .ToList();
    }
}
