using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A help request sent from the start page, kept locally as a record of who was notified and where the
/// senior was at that moment.
/// </summary>
public class EmergencyAlertRecord
{
    /// <summary>Gets or sets the unique identifier, also used as the idempotency key of the push message.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets when the help request was triggered, in UTC.</summary>
    [Indexed]
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the latitude in degrees, or <c>null</c> if no position was available.</summary>
    public double? Latitude { get; set; }

    /// <summary>Gets or sets the longitude in degrees, or <c>null</c> if no position was available.</summary>
    public double? Longitude { get; set; }

    /// <summary>Gets or sets the horizontal accuracy of the position in meters, if known.</summary>
    public double? AccuracyMeters { get; set; }

    /// <summary>Gets or sets when the position was measured, in UTC.</summary>
    public DateTime? LocationTimestampUtc { get; set; }

    /// <summary>Gets or sets a value indicating whether the position is the last known one instead of a fresh fix.</summary>
    public bool IsLastKnownLocation { get; set; }

    /// <summary>Gets or sets the ids of the notified admin contacts, separated by commas.</summary>
    public string RecipientIds { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional message sent with the alert.</summary>
    public string? Message { get; set; }

    /// <summary>Gets or sets the delivery state.</summary>
    public EmergencyAlertStatus Status { get; set; }

    /// <summary>Gets or sets when the push backend accepted the alert, in UTC.</summary>
    public DateTime? SentAtUtc { get; set; }

    /// <summary>Gets or sets a value indicating whether the first emergency contact was called afterwards.</summary>
    public bool IsCallPlaced { get; set; }

    /// <summary>Gets a value indicating whether the record carries a position.</summary>
    [Ignore]
    public bool HasLocation => Latitude is not null && Longitude is not null;
}
