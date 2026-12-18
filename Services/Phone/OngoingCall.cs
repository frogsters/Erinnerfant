namespace Erinnerfant.Services.Phone;

/// <summary>State of a call in the own call screen (issue #97).</summary>
public enum PhoneCallState
{
    /// <summary>An incoming call is ringing.</summary>
    Ringing,

    /// <summary>An outgoing call is being dialed.</summary>
    Dialing,

    /// <summary>The call is being set up by the network.</summary>
    Connecting,

    /// <summary>Both sides are connected.</summary>
    Active,

    /// <summary>The call is on hold, e.g. while a second call is answered.</summary>
    Holding,

    /// <summary>The call is being ended.</summary>
    Disconnecting,

    /// <summary>The call has ended.</summary>
    Disconnected
}

/// <summary>A call handled by Erinnerfant as the default phone app (issue #97).</summary>
/// <param name="Id">Id of the call, unique while it lasts.</param>
/// <param name="PhoneNumber">The other side's number, or <c>null</c> if withheld.</param>
/// <param name="ContactName">The other side's name from the address book, or <c>null</c> if unknown.</param>
/// <param name="IsIncoming">Whether the other side called.</param>
/// <param name="State">The current state.</param>
/// <param name="AddedAtUtc">When the call was first reported.</param>
/// <param name="ConnectedAtUtc">When the call was first connected, or <c>null</c> if it was not yet.</param>
public sealed record OngoingCall(
    string Id,
    string? PhoneNumber,
    string? ContactName,
    bool IsIncoming,
    PhoneCallState State,
    DateTime AddedAtUtc,
    DateTime? ConnectedAtUtc = null,
    string? PhotoUri = null)
{
    /// <summary>Gets a value indicating whether the call has ended or is ending.</summary>
    public bool IsEnding => State is PhoneCallState.Disconnecting or PhoneCallState.Disconnected;
}

/// <summary>Microphone and loudspeaker of the running call.</summary>
/// <param name="IsMuted">Whether the microphone is muted.</param>
/// <param name="IsSpeakerOn">Whether the sound comes from the loudspeaker.</param>
public sealed record CallAudioStatus(bool IsMuted, bool IsSpeakerOn)
{
    /// <summary>Gets the status of a new call: microphone on, earpiece.</summary>
    public static CallAudioStatus Default { get; } = new(false, false);
}
