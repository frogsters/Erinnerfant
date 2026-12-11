using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Condensed location where the senior stayed at least ten minutes, with the number of such stays.
/// From the third visit an automatically detected <see cref="Place"/> is suggested for it.
/// </summary>
/// <remarks>Clusters are condensed data and are never purged by the retention period.</remarks>
public class LocationCluster
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the latitude of the center in degrees, averaged over all visits.</summary>
    public double Latitude { get; set; }

    /// <summary>Gets or sets the longitude of the center in degrees, averaged over all visits.</summary>
    public double Longitude { get; set; }

    /// <summary>Gets or sets the number of stays.</summary>
    public int VisitCount { get; set; }

    /// <summary>Gets or sets the start of the first stay in UTC.</summary>
    public DateTime FirstVisitUtc { get; set; }

    /// <summary>Gets or sets the end of the latest stay in UTC.</summary>
    public DateTime LastVisitUtc { get; set; }

    /// <summary>Gets or sets the place the cluster belongs to, or <c>null</c> while none exists.</summary>
    [Indexed]
    public Guid? PlaceId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin deleted the place suggested for this cluster,
    /// so it is never suggested again.
    /// </summary>
    public bool IsSuppressed { get; set; }
}
