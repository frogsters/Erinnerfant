namespace Erinnerfant.Services.Security;

/// <summary>
/// Outcome of a biometric prompt. Every result except <see cref="Succeeded"/> leads to the user PIN.
/// </summary>
public enum BiometricAuthResult
{
    /// <summary>The fingerprint or face was recognized.</summary>
    Succeeded,

    /// <summary>Not recognized, e.g. after too many attempts or because the sensor is locked.</summary>
    Failed,

    /// <summary>The user dismissed the prompt or chose the PIN instead.</summary>
    Canceled,

    /// <summary>Biometrics are not available on this device, see <see cref="BiometricAvailability"/>.</summary>
    Unavailable,

    /// <summary>The platform reported an unexpected error.</summary>
    Error
}
