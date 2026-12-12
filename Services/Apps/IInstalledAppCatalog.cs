using Erinnerfant.Models;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// Lists the launchable apps installed on the device (issue #38), excluding Erinnerfant itself.
/// </summary>
public interface IInstalledAppCatalog
{
    /// <summary>Gets a value indicating whether the platform can list and launch other apps.</summary>
    bool IsSupported { get; }

    /// <summary>Lists the launchable apps sorted by name, each with a cached icon where available.</summary>
    /// <param name="packageNames">Restricts the result to these packages, e.g. the configured ones; <c>null</c> for all.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<IReadOnlyList<InstalledAppInfo>> GetLaunchableAppsAsync(
        IReadOnlyCollection<string>? packageNames = null,
        CancellationToken cancellationToken = default);
}
