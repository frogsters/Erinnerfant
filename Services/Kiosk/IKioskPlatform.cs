namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// Platform access for the optional kiosk mode (issue #30): Android screen pinning and the home launcher alias.
/// Members may throw; <see cref="IKioskService"/> guards and logs every call.
/// </summary>
public interface IKioskPlatform
{
    /// <summary>Gets a value indicating whether the platform supports screen pinning and a home launcher.</summary>
    bool IsSupported { get; }

    /// <summary>Gets the current lock task state.</summary>
    KioskLockState LockState { get; }

    /// <summary>Gets a value indicating whether the home launcher entry of the app is enabled.</summary>
    bool IsHomeLauncherEnabled { get; }

    /// <summary>Gets a value indicating whether the app is the default home app of the device.</summary>
    bool IsDefaultHomeApp { get; }

    /// <summary>Asks the system to pin the shown activity to the screen; Android asks the user to confirm.</summary>
    void StartLockTask();

    /// <summary>Ends screen pinning of the shown activity.</summary>
    void StopLockTask();

    /// <summary>Enables or disables the home launcher entry of the app.</summary>
    /// <param name="enabled">Whether the system may offer the app as home app.</param>
    void SetHomeLauncherEnabled(bool enabled);

    /// <summary>Opens the system settings for choosing the default home app.</summary>
    void OpenHomeSettings();
}
