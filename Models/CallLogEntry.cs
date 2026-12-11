namespace Erinnerfant.Models;

/// <summary>
/// One entry of the device call log as read by the platform; not stored by the app.
/// </summary>
public sealed record CallLogEntry
{
    /// <summary>Gets the id of the entry in the device call log, stable for the entry's lifetime.</summary>
    public required string ExternalCallId { get; init; }

    /// <summary>Gets the phone number, or <c>null</c> for withheld numbers.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Gets the contact name cached by the call log, or <c>null</c> for unknown numbers.</summary>
    public string? ContactName { get; init; }

    /// <summary>Gets the talk time in seconds; <c>0</c> for calls that did not connect.</summary>
    public int DurationSeconds { get; init; }

    /// <summary>Gets the direction of the call.</summary>
    public CallDirection Direction { get; init; }

    /// <summary>Gets the start of the call in UTC.</summary>
    public DateTime TimestampUtc { get; init; }

    /// <summary>
    /// Gets a value indicating whether a conversation took place, i.e. an answered or made call with
    /// talk time; only such calls are worth a note.
    /// </summary>
    public bool IsCompletedConversation =>
        Direction is CallDirection.Incoming or CallDirection.Outgoing && DurationSeconds > 0;

    /// <summary>Gets the end of the call in UTC.</summary>
    public DateTime EndedAtUtc => TimestampUtc.AddSeconds(DurationSeconds);
}
