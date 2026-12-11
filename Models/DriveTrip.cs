using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A raw trip in a vehicle; its positions are <see cref="LocationSample"/>s with <see cref="LocationSample.TripId"/>.
/// </summary>
/// <remarks>
/// Raw trips are stored for a later, separate evaluation and are not evaluated yet. They are deleted with
/// their positions once they are older than the configured <see cref="RawDataRetention"/>.
/// </remarks>
public class DriveTrip
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the start in UTC.</summary>
    [Indexed]
    public DateTime StartedAtUtc { get; set; }

    /// <summary>Gets or sets the end in UTC, or <c>null</c> while the trip is running.</summary>
    [Indexed]
    public DateTime? EndedAtUtc { get; set; }

    /// <summary>Gets or sets what detected the trip.</summary>
    public DriveTripTrigger Trigger { get; set; }

    /// <summary>Gets or sets the vehicle place, or <c>null</c> if the trip was not in the senior's vehicle.</summary>
    public Guid? VehiclePlaceId { get; set; }

    /// <summary>
    /// Gets or sets the distance driven in meters, summed up from the trip's location samples when it ended; <c>null</c>
    /// for open trips and trips recorded before version 1.8.
    /// </summary>
    public double? DistanceMeters { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded this record from scoring and proactive evaluation
    /// (soft exclude, issues #22 and #26); the raw record is kept for audit and can be included again.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }
}
