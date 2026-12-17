namespace Erinnerfant.Services.Security;

/// <summary>
/// Manages the separately stored admin PIN and user PIN and the biometric unlock setting of the user tier.
/// </summary>
/// <remarks>
/// PINs are stored only as salted hashes in <see cref="ISecureKeyValueStore"/>, never in plain text and
/// never in preferences or SQLite. Wrong attempts are counted per <see cref="PinKind"/>; after
/// <see cref="SecurityService.MaxFailedAttempts"/> wrong attempts further checks are refused for
/// <see cref="SecurityService.LockoutDuration"/>.
/// </remarks>
public interface ISecurityService
{
    /// <summary>Gets a value indicating whether a PIN of the given kind has been set up.</summary>
    Task<bool> HasPinAsync(PinKind kind);

    /// <summary>Sets or replaces the PIN of the given kind and resets its wrong-attempt counter.</summary>
    Task<PinChangeResult> SetPinAsync(PinKind kind, string pin);

    /// <summary>Removes the user PIN and therefore also biometric unlock, which needs it as fallback.</summary>
    Task RemoveUserPinAsync();

    /// <summary>Checks <paramref name="pin"/> against the stored PIN of the given kind only.</summary>
    Task<PinVerificationResult> VerifyPinAsync(PinKind kind, string pin);

    /// <summary>Gets how long checks of the given PIN are still refused after too many wrong attempts; zero if not locked.</summary>
    Task<TimeSpan> GetLockoutRemainingAsync(PinKind kind);

    /// <summary>Gets a value indicating whether the user tier may be unlocked with biometrics.</summary>
    Task<bool> IsBiometricUnlockEnabledAsync();

    /// <summary>
    /// Switches biometric unlock of the user tier. Enabling requires a user PIN as fallback, available
    /// biometrics and one successful biometric prompt as confirmation.
    /// </summary>
    Task<BiometricSetupResult> SetBiometricUnlockEnabledAsync(bool enabled);
}
