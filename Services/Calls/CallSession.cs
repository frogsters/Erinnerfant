using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// The call in progress as the <see cref="CallTracker"/> pieces it together (issue #69): who it is with comes from the call
/// screening service or the in-app dialer, its course from the phone state.
/// </summary>
public sealed record CallSession
{
    /// <summary>Gets or sets the phone number, or <c>null</c> while it is unknown.</summary>
    public string? PhoneNumber { get; set; }

    /// <summary>Gets or sets the direction: <see cref="CallDirection.Incoming"/>, <see cref="CallDirection.Outgoing"/> or unknown.</summary>
    public CallDirection Direction { get; set; }

    /// <summary>Gets or sets when the first event of the call arrived, in UTC.</summary>
    public DateTime StartedAtUtc { get; set; }

    /// <summary>Gets or sets when the phone started ringing, in UTC; <c>null</c> for outgoing calls.</summary>
    public DateTime? RingingAtUtc { get; set; }

    /// <summary>Gets or sets when the call was answered or dialed, in UTC.</summary>
    public DateTime? OffHookAtUtc { get; set; }

    /// <summary>Gets or sets a value indicating whether the call was started from Erinnerfant's contact tiles.</summary>
    public bool StartedInApp { get; set; }

    /// <summary>Gets a value indicating whether the phone state has reported the call yet.</summary>
    public bool HasStarted => RingingAtUtc is not null || OffHookAtUtc is not null;
}
