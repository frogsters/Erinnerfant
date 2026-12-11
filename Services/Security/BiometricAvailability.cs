namespace Erinnerfant.Services.Security;

/// <summary>
/// Whether the device can authenticate the user with a fingerprint or face.
/// </summary>
public enum BiometricAvailability
{
    /// <summary>Biometric hardware is present and at least one biometric is enrolled.</summary>
    Available,

    /// <summary>Hardware is present, but no fingerprint or face is enrolled in the device settings.</summary>
    NotEnrolled,

    /// <summary>The device has no usable biometric hardware.</summary>
    NoHardware,

    /// <summary>The platform or OS version is not supported by the app.</summary>
    Unsupported
}
