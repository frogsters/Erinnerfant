namespace Erinnerfant.Services.Features;

/// <summary>
/// Decides whether this installation may use a feature package, independent of the admin's switches.
/// </summary>
/// <remarks>
/// This is the extension point for licensing: a later implementation can evaluate a license key or a
/// monthly flat-rate subscription per package (e.g. for <see cref="FeaturePackageNames.AiHelper"/>)
/// without changing <see cref="IFeatureFlagService"/> or any of its callers.
/// </remarks>
public interface IPackageEntitlementProvider
{
    /// <summary>Raised when entitlements have changed, e.g. after a subscription was renewed or ended.</summary>
    event EventHandler? EntitlementsChanged;

    /// <summary>Gets a value indicating whether the installation is entitled to use <paramref name="packageName"/>.</summary>
    /// <param name="packageName">Package key, see <see cref="FeaturePackageNames"/>.</param>
    /// <remarks>Must be fast and non-blocking; it is queried from the UI thread.</remarks>
    bool IsEntitled(string packageName);

    /// <summary>Refreshes cached entitlements, e.g. from a license server; must not throw when offline.</summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
