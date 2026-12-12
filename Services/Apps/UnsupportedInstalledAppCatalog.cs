using Erinnerfant.Models;

namespace Erinnerfant.Services.Apps;

/// <summary><see cref="IInstalledAppCatalog"/> for platforms that cannot launch other apps; always empty.</summary>
public sealed class UnsupportedInstalledAppCatalog : IInstalledAppCatalog
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<InstalledAppInfo>> GetLaunchableAppsAsync(
        IReadOnlyCollection<string>? packageNames = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<InstalledAppInfo>>([]);
}
