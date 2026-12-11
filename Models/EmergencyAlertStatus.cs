namespace Erinnerfant.Models;

/// <summary>
/// Delivery state of an <see cref="EmergencyAlertRecord"/>; stored as a number, so existing values must never change.
/// </summary>
public enum EmergencyAlertStatus
{
    /// <summary>The alert was stored and is being delivered.</summary>
    Pending = 0,

    /// <summary>The push backend accepted the alert for all admin contacts.</summary>
    Sent = 1,

    /// <summary>The alert is kept on the device because no push backend or no internet was available.</summary>
    QueuedOffline = 2,

    /// <summary>No admin contact is configured, so nobody could be notified.</summary>
    NoRecipients = 3,

    /// <summary>The push backend rejected the alert or delivery failed for another reason.</summary>
    Failed = 4
}
