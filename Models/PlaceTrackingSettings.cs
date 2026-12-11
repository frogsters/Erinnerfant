using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Settings and bookkeeping of the location tracking. A single row in SQLite, which is not part of the
/// Android backup, so the switch applies to this installation only.
/// </summary>
public class PlaceTrackingSettings
{
    /// <summary>Primary key of the only row.</summary>
    public const int SingletonId = 1;

    /// <summary>Gets or sets the primary key, always <see cref="SingletonId"/>.</summary>
    [PrimaryKey]
    public int Id { get; set; } = SingletonId;

    /// <summary>Gets or sets a value indicating whether the admin switched the tracking on; off by default.</summary>
    public bool IsTrackingEnabled { get; set; }

    /// <summary>Gets or sets how long raw trips are kept.</summary>
    public RawDataRetention Retention { get; set; } = RawDataRetention.TwentyFourMonths;

    /// <summary>Gets or sets when expired raw trips were last purged in UTC.</summary>
    public DateTime? LastPurgeUtc { get; set; }

    /// <summary>
    /// Gets or sets the time from which raw positions still have to be checked for stays, in UTC;
    /// <c>null</c> before the first check.
    /// </summary>
    public DateTime? StaysProcessedUntilUtc { get; set; }
}
