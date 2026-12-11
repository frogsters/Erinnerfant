using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One condensed visit: a stay of at least ten minutes at a <see cref="LocationCluster"/>, or a trip with
/// the vehicle <see cref="Place"/>.
/// </summary>
/// <remarks>Visits are condensed data and are never purged by the retention period.</remarks>
public class PlaceVisit
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the cluster of a stay, or <c>null</c> for vehicle trips.</summary>
    [Indexed]
    public Guid? ClusterId { get; set; }

    /// <summary>Gets or sets the place visited, or <c>null</c> while the cluster has no place.</summary>
    [Indexed]
    public Guid? PlaceId { get; set; }

    /// <summary>Gets or sets the raw trip of a vehicle visit; cleared when the raw trip is purged.</summary>
    public Guid? DriveTripId { get; set; }

    /// <summary>Gets or sets the arrival in UTC.</summary>
    [Indexed]
    public DateTime ArrivedAtUtc { get; set; }

    /// <summary>Gets or sets the departure in UTC.</summary>
    public DateTime DepartedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded this record from scoring and proactive evaluation
    /// (soft exclude, issues #22 and #26); the raw record is kept for audit and can be included again.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }
}
