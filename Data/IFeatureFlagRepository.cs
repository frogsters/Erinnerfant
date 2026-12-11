using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the feature packages and flags, see <see cref="FeaturePackage"/> and <see cref="FeatureFlag"/>.
/// </summary>
public interface IFeatureFlagRepository
{
    /// <summary>Gets all packages with their <see cref="FeaturePackage.Features"/> filled.</summary>
    Task<IReadOnlyList<FeaturePackage>> GetPackagesAsync();

    /// <summary>Inserts or updates packages and flags in one transaction.</summary>
    Task SaveAsync(IEnumerable<FeaturePackage> packages, IEnumerable<FeatureFlag> flags);
}
