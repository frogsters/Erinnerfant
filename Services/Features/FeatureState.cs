namespace Erinnerfant.Services.Features;

/// <summary>
/// Current state of one feature, as shown in the admin's feature management.
/// </summary>
/// <param name="Name">Feature key, see <see cref="FeatureNames"/>.</param>
/// <param name="IsSwitchedOn">Whether the admin has switched the feature itself on.</param>
/// <param name="IsEnabled">Whether the feature is usable, i.e. switched on and its package enabled.</param>
public sealed record FeatureState(string Name, bool IsSwitchedOn, bool IsEnabled);

/// <summary>
/// Current state of one feature package with its features, as shown in the admin's feature management.
/// </summary>
/// <param name="Name">Package key, see <see cref="FeaturePackageNames"/>.</param>
/// <param name="IsSwitchedOn">Whether the admin has switched the package on.</param>
/// <param name="IsEntitled">Whether the installation is entitled to the package, see <see cref="IPackageEntitlementProvider"/>.</param>
/// <param name="Features">The features of the package in display order.</param>
public sealed record FeaturePackageState(string Name, bool IsSwitchedOn, bool IsEntitled, IReadOnlyList<FeatureState> Features)
{
    /// <summary>Gets a value indicating whether the package is usable, i.e. switched on and entitled.</summary>
    public bool IsEnabled => IsSwitchedOn && IsEntitled;
}
