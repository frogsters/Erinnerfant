using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A bundle of features (e.g. base, memory plus, family, AI helper) that can be switched on or off
/// per installation and later be coupled to a license key or a monthly flat-rate subscription.
/// </summary>
public class FeaturePackage
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the unique, stable package key, see <c>FeaturePackageNames</c>.</summary>
    [Indexed(Unique = true)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the admin has switched the package on; its features are
    /// only available while it is on.
    /// </summary>
    public bool IsEnabled { get; set; }

    /// <summary>Gets or sets the features of the package; filled by the repository, not stored in this table.</summary>
    [Ignore]
    public IReadOnlyList<FeatureFlag> Features { get; set; } = Array.Empty<FeatureFlag>();
}
