using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Outcome of one background check, see <see cref="ICallLogService.CheckForNewCallAsync"/>.
/// </summary>
public enum CallCheckStatus
{
    /// <summary>The <c>CallLog</c> feature is switched off.</summary>
    FeatureDisabled,

    /// <summary>The platform does not allow reading the call log (iOS).</summary>
    Unsupported,

    /// <summary>The call log permission has not been granted (yet).</summary>
    NoAccess,

    /// <summary>There is no recent completed call.</summary>
    NoNewCall,

    /// <summary>The newest completed call has already been processed.</summary>
    AlreadyProcessed,

    /// <summary>A new call was found, but notifications are not allowed; it is checked again next time.</summary>
    NotificationsUnavailable,

    /// <summary>A new call was found and recorded, but showing the notification failed.</summary>
    NotificationFailed,

    /// <summary>A new call was found, recorded and the notification was shown.</summary>
    Notified
}

/// <summary>
/// Result of <see cref="ICallLogService.CheckForNewCallAsync"/>.
/// </summary>
/// <param name="Status">What the check found.</param>
/// <param name="Call">The new call for <see cref="CallCheckStatus.Notified"/> and <see cref="CallCheckStatus.NotificationFailed"/>.</param>
public sealed record CallCheckResult(CallCheckStatus Status, CallRecord? Call = null);
