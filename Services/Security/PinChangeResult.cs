namespace Erinnerfant.Services.Security;

/// <summary>
/// Result of setting a new PIN.
/// </summary>
public enum PinChangeResult
{
    /// <summary>The new PIN has been stored.</summary>
    Saved,

    /// <summary>The input is not a four-digit PIN; nothing was stored.</summary>
    InvalidFormat,

    /// <summary>
    /// The PIN equals the other tier's PIN; nothing was stored, so knowing the user PIN never opens the admin tier.
    /// </summary>
    SameAsOtherPin
}
