using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// The per-installation switch of one feature, belonging to a <see cref="FeaturePackage"/>.
/// </summary>
public class FeatureFlag
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the unique, stable feature key, see <c>FeatureNames</c>.</summary>
    [Indexed(Unique = true)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the admin has switched the feature on.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>Gets or sets the <see cref="FeaturePackage.Id"/> of the package the feature belongs to.</summary>
    [Indexed]
    public Guid PackageId { get; set; }
}
