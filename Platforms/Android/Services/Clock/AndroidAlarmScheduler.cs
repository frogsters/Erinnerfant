using Android.App;
using Android.Content;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// <see cref="IAlarmScheduler"/> on Android (issue #106). With "Wecker und Erinnerungen" allowed
/// (<c>SCHEDULE_EXACT_ALARM</c>) the ring is an <see cref="AlarmManager.SetAlarmClock"/> alarm: to the minute, even in Doze,
/// and shown as next alarm in the status bar. Without it an inexact <see cref="AlarmManager.SetAndAllowWhileIdle"/> alarm
/// still wakes the device, possibly a few minutes late.
/// </summary>
public sealed class AndroidAlarmScheduler : IAlarmScheduler
{
    private readonly ILogger<AndroidAlarmScheduler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAlarmScheduler"/> class.
    /// </summary>
    public AndroidAlarmScheduler(ILogger<AndroidAlarmScheduler> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public void Schedule(DateTimeOffset triggerAt)
    {
        var alarms = GetAlarmManager();
        var operation = AlarmReceiver.CreateRingIntent(AppContext);
        var triggerAtMillis = triggerAt.ToUnixTimeMilliseconds();
        if (AndroidAlarmPermissionService.CanScheduleExactAlarms(alarms))
        {
            try
            {
                alarms.SetAlarmClock(new AlarmManager.AlarmClockInfo(triggerAtMillis, CreateShowIntent()), operation);
                return;
            }
            catch (Java.Lang.SecurityException ex)
            {
                // The permission was withdrawn in the meantime.
                _logger.LogWarning(ex, "Setting the exact alarm failed; falling back to an inexact one");
            }
        }

        _logger.LogWarning("Exact alarms are not allowed; the alarm may ring a few minutes late");
        alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, operation);
    }

    /// <inheritdoc />
    public void Cancel() => GetAlarmManager().Cancel(AlarmReceiver.CreateRingIntent(AppContext));

    private static AlarmManager GetAlarmManager() =>
        AppContext.GetSystemService(Context.AlarmService) as AlarmManager
        ?? throw new InvalidOperationException("The alarm manager is unavailable.");

    /// <summary>Opens the app when the user taps the next alarm in the status bar or the quick settings.</summary>
    private static PendingIntent CreateShowIntent()
    {
        var launch = AppContext.PackageManager?.GetLaunchIntentForPackage(AppContext.PackageName!)
            ?? new Intent(AppContext, typeof(MainActivity));
        return PendingIntent.GetActivity(AppContext, AlarmReceiver.ShowRequestCode, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
    }
}
