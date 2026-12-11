using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One raw position fix of the background location tracking; stored only locally on the device.
/// </summary>
public class LocationSample
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets when the position was measured in UTC.</summary>
    [Indexed]
    public DateTime TimestampUtc { get; set; }

    /// <summary>Gets or sets the latitude in degrees (WGS 84).</summary>
    public double Latitude { get; set; }

    /// <summary>Gets or sets the longitude in degrees (WGS 84).</summary>
    public double Longitude { get; set; }

    /// <summary>Gets or sets the estimated horizontal accuracy in meters, or <c>null</c> if unknown.</summary>
    public double? AccuracyMeters { get; set; }

    /// <summary>Gets or sets the speed reported by the device in m/s, or <c>null</c> if unknown.</summary>
    public double? SpeedMetersPerSecond { get; set; }

    /// <summary>Gets or sets the raw trip this fix belongs to, or <c>null</c> outside of trips.</summary>
    [Indexed]
    public Guid? TripId { get; set; }
}
