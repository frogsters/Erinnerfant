namespace Erinnerfant.Services.Security;

/// <summary>
/// Optional app lock of the user tier: biometrics first if enabled, the user PIN as fallback.
/// </summary>
/// <remarks>
/// The lock is active only while a user PIN is set up. Unlocking the user tier never unlocks the
/// admin tier, and the admin PIN does not unlock the user tier.
/// </remarks>
public interface IUserLockService
{
    /// <summary>Gets a value indicating whether the daily functions are hidden behind the lock screen.</summary>
    bool IsLocked { get; }

    /// <summary>Raised after <see cref="IsLocked"/> has changed; may be raised on any thread.</summary>
    event EventHandler? StateChanged;

    /// <summary>Locks the user tier if a user PIN is set up, e.g. on app start or return from background.</summary>
    /// <returns>The new value of <see cref="IsLocked"/>.</returns>
    Task<bool> LockIfEnabledAsync();

    /// <summary>Gets a value indicating whether biometric unlock is enabled and currently available.</summary>
    Task<bool> IsBiometricUnlockAvailableAsync();

    /// <summary>
    /// Shows the biometric prompt if biometric unlock is available and unlocks on success. Any other
    /// result keeps the lock, so the user PIN is asked for instead.
    /// </summary>
    Task<BiometricAuthResult> TryUnlockWithBiometricsAsync(CancellationToken cancellationToken = default);

    /// <summary>Unlocks the user tier if <paramref name="userPin"/> matches the user PIN.</summary>
    Task<PinVerificationResult> UnlockWithPinAsync(string userPin);
}
