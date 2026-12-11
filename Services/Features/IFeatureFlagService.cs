namespace Erinnerfant.Services.Features;

/// <summary>
/// Central switchboard every function asks before it becomes visible or usable.
/// </summary>
/// <remarks>
/// A feature is enabled when its own flag is on, its package is on and the installation is entitled to
/// the package (<see cref="IPackageEntitlementProvider"/>). Queries are synchronous and served from an
/// in-memory cache, so view models and the UI can call them on the UI thread; until
/// <see cref="InitializeAsync"/> has loaded the stored switches, the defaults of
/// <see cref="FeatureCatalog"/> apply.
/// </remarks>
public interface IFeatureFlagService
{
    /// <summary>Raised after any flag, package or entitlement has changed; may be raised on any thread.</summary>
    event EventHandler? FlagsChanged;

    /// <summary>Gets a value indicating whether <paramref name="featureName"/> is enabled; unknown features are disabled.</summary>
    /// <param name="featureName">Feature key, see <see cref="FeatureNames"/>.</param>
    bool IsEnabled(string featureName);

    /// <summary>Gets a value indicating whether <paramref name="packageName"/> is switched on and entitled.</summary>
    /// <param name="packageName">Package key, see <see cref="FeaturePackageNames"/>.</param>
    bool IsPackageEnabled(string packageName);

    /// <summary>Gets all packages with their features in catalog order.</summary>
    IReadOnlyList<FeaturePackageState> GetPackages();

    /// <summary>
    /// Loads the stored switches and adds missing packages and features with their defaults. Safe to call
    /// more than once; failures are logged and leave the defaults in place.
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>Switches a single feature on or off and stores the choice.</summary>
    /// <exception cref="ArgumentException"><paramref name="featureName"/> is not in the <see cref="FeatureCatalog"/>.</exception>
    Task SetFeatureEnabledAsync(string featureName, bool isEnabled);

    /// <summary>Switches a package together with all of its features on or off and stores the choice.</summary>
    /// <exception cref="ArgumentException"><paramref name="packageName"/> is not in the <see cref="FeatureCatalog"/>.</exception>
    Task SetPackageEnabledAsync(string packageName, bool isEnabled);
}
