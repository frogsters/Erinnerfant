using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>A conversation the <see cref="IContactCallTracker"/> assigns to contacts.</summary>
/// <param name="PhoneNumber">The phone number, or <c>null</c> if unknown or withheld.</param>
/// <param name="ContactName">The name of the other party, used only for calls without a usable number.</param>
/// <param name="TimestampUtc">The start of the call in UTC.</param>
public sealed record ContactCall(string? PhoneNumber, string? ContactName, DateTime TimestampUtc)
{
    /// <summary>Creates the call of a device call log entry.</summary>
    public static ContactCall FromEntry(CallLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new ContactCall(entry.PhoneNumber, entry.ContactName, entry.TimestampUtc);
    }

    /// <summary>Creates the call of a processed call record.</summary>
    public static ContactCall FromRecord(CallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new ContactCall(record.PhoneNumber, record.ContactName, record.TimestampUtc);
    }
}
