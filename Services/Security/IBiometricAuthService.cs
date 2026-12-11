namespace Erinnerfant.Services.Security;

/// <summary>
/// Device-bound biometric authentication (fingerprint, face).
/// </summary>
/// <remarks>
/// Only ever used for the user tier, always with the user PIN as fallback. The admin tier must never
/// depend on this service, because the biometrics enrolled on the senior's phone belong to the senior.
/// </remarks>
public interface IBiometricAuthService
{
    /// <summary>Checks whether biometric authentication can be used right now.</summary>
    Task<BiometricAvailability> GetAvailabilityAsync();

    /// <summary>Shows the platform's biometric prompt.</summary>
    /// <param name="cancellationToken">Closes the prompt when canceled.</param>
    Task<BiometricAuthResult> AuthenticateAsync(CancellationToken cancellationToken = default);
}
