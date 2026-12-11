namespace Erinnerfant.Services.Emergency;

/// <summary>A help request as sent to the push backend, which notifies the devices of the recipients.</summary>
/// <param name="AlertId">Id of the stored request; the backend uses it to ignore duplicates of a resend.</param>
/// <param name="CreatedAtUtc">When the help button was pressed.</param>
/// <param name="SenderName">Name of the senior, or <c>null</c> before setup.</param>
/// <param name="Recipients">The admin contacts to notify.</param>
/// <param name="Location">The position, or <c>null</c> if none was available.</param>
/// <param name="Message">The message shown to the recipients.</param>
public sealed record EmergencyPushMessage(
    Guid AlertId,
    DateTimeOffset CreatedAtUtc,
    string? SenderName,
    IReadOnlyList<EmergencyPushRecipient> Recipients,
    EmergencyLocation? Location,
    string? Message);

/// <summary>A recipient of a help request.</summary>
/// <param name="PersonId">Id of the admin contact.</param>
/// <param name="Name">Display name of the admin contact.</param>
public sealed record EmergencyPushRecipient(Guid PersonId, string Name);
