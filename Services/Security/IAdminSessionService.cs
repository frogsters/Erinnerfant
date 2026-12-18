namespace Erinnerfant.Services.Security;

/// <summary>
/// Tracks whether the admin tier (settings, setup, people, roles, PINs) is unlocked on this device.
/// </summary>
/// <remarks>
/// The admin tier is unlocked exclusively with the admin PIN; biometrics are deliberately not a
/// dependency of this service. The session starts locked and is not persisted, so every app start
/// begins in the user tier. A later remote family access can open its own session behind this interface.
/// </remarks>
public interface IAdminSessionService
{
    /// <summary>Gets a value indicating whether the admin tier is currently unlocked.</summary>
    bool IsAdminUnlocked { get; }

    /// <summary>Raised after <see cref="IsAdminUnlocked"/> has changed; may be raised on any thread.</summary>
    event EventHandler? StateChanged;

    /// <summary>Gets a value indicating whether an admin PIN has been set up yet.</summary>
    Task<bool> IsAdminPinConfiguredAsync();

    /// <summary>Unlocks the admin tier if <paramref name="adminPin"/> matches the admin PIN.</summary>
    Task<PinVerificationResult> UnlockAsync(string adminPin);

    /// <summary>
    /// Sets up the first admin PIN and unlocks the admin tier, guiding the caregiver on first use.
    /// </summary>
    /// <exception cref="InvalidOperationException">An admin PIN already exists; it can only be changed when unlocked.</exception>
    Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin);

    /// <summary>Locks the admin tier; does nothing if it is already locked.</summary>
    void Lock(AdminLockReason reason);

    /// <summary>
    /// Locks the admin tier if nobody touched the app for <see cref="AdminSessionService.InactivityTimeout"/>, e.g. while
    /// the app was in the background and its timer did not run; does nothing otherwise (issue #157).
    /// </summary>
    void CheckInactivity();
}
