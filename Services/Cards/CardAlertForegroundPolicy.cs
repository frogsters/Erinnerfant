namespace Erinnerfant.Services.Cards;

/// <summary>
/// Decides whether a card alert may use the in-app tone (issue #33): only while the app is in the foreground, the screen
/// is on and the device is unlocked. With a dark or locked screen a foreground service can keep the process in the
/// foreground state, so the notification with the trumpet sound is used instead.
/// </summary>
public static class CardAlertForegroundPolicy
{
    /// <summary>Gets whether the app is visibly in use.</summary>
    /// <param name="processInForeground">Whether Android reports the process as foreground.</param>
    /// <param name="screenInteractive">Whether the screen is on (<c>PowerManager.IsInteractive</c>).</param>
    /// <param name="keyguardLocked">Whether the lock screen is showing.</param>
    public static bool IsAppInForeground(bool processInForeground, bool screenInteractive, bool keyguardLocked) =>
        processInForeground && screenInteractive && !keyguardLocked;
}
