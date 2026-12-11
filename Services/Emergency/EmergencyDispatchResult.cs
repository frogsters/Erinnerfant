using Erinnerfant.Models;

namespace Erinnerfant.Services.Emergency;

/// <summary>Outcome of dispatching a help request.</summary>
/// <param name="Status">
/// <see cref="EmergencyAlertStatus.Sent"/>, <see cref="EmergencyAlertStatus.QueuedOffline"/>,
/// <see cref="EmergencyAlertStatus.NoRecipients"/> or <see cref="EmergencyAlertStatus.Failed"/>.
/// </param>
/// <param name="AlertId">Id of the stored request.</param>
/// <param name="RecipientCount">Number of admin contacts the request is addressed to.</param>
/// <param name="HasLocation">Whether a position was included.</param>
public sealed record EmergencyDispatchResult(EmergencyAlertStatus Status, Guid AlertId, int RecipientCount, bool HasLocation);
