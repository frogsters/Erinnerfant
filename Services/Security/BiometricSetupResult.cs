namespace Erinnerfant.Services.Security;

/// <summary>
/// Result of switching biometric unlock of the user tier on or off.
/// </summary>
public enum BiometricSetupResult
{
    /// <summary>Biometric unlock is now on.</summary>
    Enabled,

    /// <summary>Biometric unlock is now off.</summary>
    Disabled,

    /// <summary>Not enabled, because a user PIN is required as fallback.</summary>
    UserPinRequired,

    /// <summary>Not enabled, because the device cannot use biometrics.</summary>
    Unavailable,

    /// <summary>Not enabled, because the confirming biometric prompt did not succeed.</summary>
    NotConfirmed
}
