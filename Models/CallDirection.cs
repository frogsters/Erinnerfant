namespace Erinnerfant.Models;

/// <summary>
/// Direction of a phone call; stored as its numeric value, so new values are only ever appended.
/// </summary>
public enum CallDirection
{
    /// <summary>A call the user answered.</summary>
    Incoming,

    /// <summary>A call the user made.</summary>
    Outgoing,

    /// <summary>A call that was not answered, rejected or blocked.</summary>
    Missed,

    /// <summary>Any other entry, e.g. a voicemail.</summary>
    Unknown,

    /// <summary>An incoming call the user declined (issue #153); stored separately from <see cref="Missed"/> since then.</summary>
    Rejected,

    /// <summary>A call blocked by the device, e.g. a blocked or spam number (issue #155).</summary>
    Blocked
}
