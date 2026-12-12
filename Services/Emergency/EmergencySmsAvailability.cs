namespace Erinnerfant.Services.Emergency;

/// <summary>Whether the location text message of a help request can go out on this device (issue #51).</summary>
public enum EmergencySmsAvailability
{
    /// <summary>The device cannot send text messages.</summary>
    Unsupported,

    /// <summary>Text messages are possible, but the permission is missing.</summary>
    PermissionMissing,

    /// <summary>The message goes out automatically with every help request.</summary>
    Ready
}
