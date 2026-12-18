using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// A phone call the app has processed: detected in the device call log or entered manually.
/// </summary>
/// <remarks>
/// The unique <see cref="ExternalCallId"/> makes sure the background check notifies about every call
/// only once. The note on the call is an <see cref="Event"/> with <see cref="EventSource.CallLog"/>
/// whose <see cref="Event.SourceReferenceId"/> is this record's <see cref="Id"/>.
/// </remarks>
public class CallRecord
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the id of the entry in the device call log; <c>null</c> for calls entered manually.
    /// </summary>
    [Indexed(Unique = true)]
    public string? ExternalCallId { get; set; }

    /// <summary>Gets or sets the phone number, or <c>null</c> if unknown or withheld.</summary>
    public string? PhoneNumber { get; set; }

    /// <summary>Gets or sets the contact name from the call log, or <c>null</c> if unknown.</summary>
    public string? ContactName { get; set; }

    /// <summary>Gets or sets the talk time in seconds; <c>0</c> if unknown.</summary>
    public int DurationSeconds { get; set; }

    /// <summary>Gets or sets the direction of the call.</summary>
    public CallDirection Direction { get; set; }

    /// <summary>Gets or sets the start of the call in UTC.</summary>
    [Indexed]
    public DateTime TimestampUtc { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the call was silenced by a call screening service or spam
    /// filter, from the missed reason of the device call log (issue #155).
    /// </summary>
    public bool IsScreeningSilenced { get; set; }

    /// <summary>Gets or sets the person the call was with, or <c>null</c> if no known person matches.</summary>
    public Guid? PersonId { get; set; }

    /// <summary>
    /// Gets or sets when the "Worum ging es?" notification was shown in UTC; <c>null</c> if none was shown.
    /// </summary>
    public DateTime? NotifiedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded this call from scoring and proactive evaluation
    /// (soft exclude, issues #22 and #26); the raw record is kept for audit and can be included again.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }

    /// <summary>Gets a value indicating whether the call was entered manually instead of read from the call log.</summary>
    [Ignore]
    public bool IsManual => ExternalCallId is null;

    /// <summary>Creates a record for a call read from the device call log.</summary>
    /// <param name="entry">The call log entry.</param>
    /// <param name="personId">The matched person, or <c>null</c>.</param>
    public static CallRecord FromEntry(CallLogEntry entry, Guid? personId)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new CallRecord
        {
            Id = Guid.NewGuid(),
            ExternalCallId = entry.ExternalCallId,
            PhoneNumber = entry.PhoneNumber,
            ContactName = entry.ContactName,
            DurationSeconds = entry.DurationSeconds,
            Direction = entry.Direction,
            TimestampUtc = entry.TimestampUtc,
            PersonId = personId,
            IsScreeningSilenced = entry.IsScreeningSilenced
        };
    }
}
