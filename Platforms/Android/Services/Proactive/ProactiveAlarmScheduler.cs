using Android.App;
using Android.Content;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Proactive;

/// <summary>
/// Schedules the next proactive check with <see cref="AlarmManager.SetAndAllowWhileIdle"/>, which wakes the device in
/// Doze and Samsung One UI idle states where periodic jobs may be deferred (issue #33). Each alarm schedules the next one.
/// </summary>
public static class ProactiveAlarmScheduler
{
    private const int RequestCode = 41_004;

    /// <summary>Time until the next wake-up.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    /// <summary>Schedules the next wake-up unless one is already pending.</summary>
    public static void EnsureScheduled(ILogger? logger = null) => Schedule(logger, replace: false);

    /// <summary>Schedules the next wake-up and replaces a pending one.</summary>
    public static void ScheduleNext(ILogger? logger = null) => Schedule(logger, replace: true);

    private static void Schedule(ILogger? logger, bool replace)
    {
        try
        {
            var context = AndroidApplication.Context;
            if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
            {
                return;
            }

            var pending = PendingIntent.GetBroadcast(
                context,
                RequestCode,
                new Intent(context, typeof(ProactiveAlarmReceiver)),
                PendingIntentFlags.Immutable | (replace ? PendingIntentFlags.UpdateCurrent : PendingIntentFlags.NoCreate));
            if (!replace && pending is not null)
            {
                return;
            }

            pending ??= PendingIntent.GetBroadcast(
                context,
                RequestCode,
                new Intent(context, typeof(ProactiveAlarmReceiver)),
                PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
            var triggerAt = Java.Lang.JavaSystem.CurrentTimeMillis() + (long)Interval.TotalMilliseconds;
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAt, pending!);
        }
        catch (Java.Lang.Exception ex)
        {
            logger?.LogError(ex, "Scheduling the proactive wake-up alarm failed");
        }
    }
}
