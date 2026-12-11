using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>A conversation the <see cref="IContactCallTracker"/> assigns to contacts.</summary>
/// <param name="PhoneNumber">The phone number, or <c>null</c> if unknown or withheld.</param>
/// <param name="ContactName">The name of the other party, used only for calls without a usable number.</param>
/// <param name="TimestampUtc">The start of the call in UTC.</param>
/// <param name="DurationSeconds">The length of the call, or <c>null</c> if unknown, e.g. for calls entered manually.</param>
public sealed record ContactCall(string? PhoneNumber, string? ContactName, DateTime TimestampUtc, int? DurationSeconds = null)
{
    /// <summary>
    /// Gets a value indicating whether the call counts as contacted (issue #22): it lasted at least
    /// <paramref name="minimumSeconds"/>, or its length is unknown because the user entered it deliberately.
    /// </summary>
    public bool CountsAsContacted(int minimumSeconds) => DurationSeconds is not { } seconds || seconds >= minimumSeconds;

    /// <summary>Creates the call of a device call log entry.</summary>
    public static ContactCall FromEntry(CallLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new ContactCall(entry.PhoneNumber, entry.ContactName, entry.TimestampUtc, entry.DurationSeconds);
    }

    /// <summary>Creates the call of a processed call record; manually entered calls have no known length.</summary>
    public static ContactCall FromRecord(CallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new ContactCall(record.PhoneNumber, record.ContactName, record.TimestampUtc, record.IsManual ? null : record.DurationSeconds);
    }
}
