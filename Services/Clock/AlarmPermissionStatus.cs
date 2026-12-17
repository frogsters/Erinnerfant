namespace Erinnerfant.Services.Clock;

/// <summary>
/// What the system allows the alarms (issue #106).
/// </summary>
/// <param name="CanRingExactly">Whether the alarm may ring to the minute ("Wecker und Erinnerungen"); otherwise it may ring a few minutes late.</param>
/// <param name="CanShowFullScreen">Whether the ringing alarm may cover the lock screen; otherwise it shows as a notification there.</param>
/// <param name="CanNotify">Whether notifications, and with them the alarm sound in the background, are allowed.</param>
public sealed record AlarmPermissionStatus(bool CanRingExactly, bool CanShowFullScreen, bool CanNotify)
{
    /// <summary>The status where everything is allowed.</summary>
    public static AlarmPermissionStatus Granted { get; } = new(true, true, true);

    /// <summary>Gets a value indicating whether everything the alarms need is allowed.</summary>
    public bool IsComplete => CanRingExactly && CanShowFullScreen && CanNotify;
}
