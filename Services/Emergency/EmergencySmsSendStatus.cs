namespace Erinnerfant.Services.Emergency;

/// <summary>Outcome of handing a location text message to the system (issue #51).</summary>
public enum EmergencySmsSendStatus
{
    /// <summary>The mobile network confirmed that every part of the message was sent.</summary>
    Sent,

    /// <summary>The message was handed to the system, but no confirmation arrived in time.</summary>
    HandedToSystem,

    /// <summary>The device cannot send text messages.</summary>
    Unsupported,

    /// <summary>The permission to send text messages is missing.</summary>
    PermissionMissing,

    /// <summary>The phone number is empty or not dialable.</summary>
    InvalidNumber,

    /// <summary>No mobile network is available, e.g. without service or in airplane mode.</summary>
    NoService,

    /// <summary>The text message service or the system rejected the message.</summary>
    Failed
}
