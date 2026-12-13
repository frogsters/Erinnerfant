using Android.App;
using Android.Content;
using Erinnerfant.Services.Demo;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Demo;

/// <summary>
/// <see cref="IDemoNotificationScheduler"/> on Android (issue #73): an inexact
/// <see cref="AlarmManager.SetAndAllowWhileIdle"/> alarm wakes <see cref="DemoNotificationReceiver"/> even with a locked
/// screen. It needs no exact-alarm permission; for delays of a few seconds Android delivers it within seconds.
/// </summary>
public sealed class AndroidDemoNotificationScheduler : IDemoNotificationScheduler
{
    private const int RequestCodeBase = 41_100;

    private readonly ILogger<AndroidDemoNotificationScheduler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDemoNotificationScheduler"/> class.
    /// </summary>
    public AndroidDemoNotificationScheduler(ILogger<AndroidDemoNotificationScheduler> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public void Schedule(DemoNotificationKind kind, TimeSpan delay)
    {
        var context = AndroidApplication.Context;
        if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
        {
            throw new InvalidOperationException("The alarm manager is unavailable.");
        }

        var intent = new Intent(context, typeof(DemoNotificationReceiver))
            .PutExtra(DemoNotificationReceiver.KindExtra, (int)kind)!;
        var pending = PendingIntent.GetBroadcast(
            context,
            RequestCodeBase + (int)kind,
            intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
        var triggerAt = Java.Lang.JavaSystem.CurrentTimeMillis() + (long)Math.Max(delay.TotalMilliseconds, 1000);
        alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAt, pending);
        _logger.LogDebug("Demo notification alarm {Kind} set", kind);
    }
}
