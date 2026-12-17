using System.Globalization;
using Android.App;
using Android.Content;
using Android.OS;
using Erinnerfant.Models;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// Receives the alarm wake-up and the answers from the alarm notification (issue #106). Only Erinnerfant itself sends
/// these intents, so the receiver is not exported.
/// </summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.AlarmReceiver", Exported = false)]
public sealed class AlarmReceiver : BroadcastReceiver
{
    /// <summary>Action of the wake-up for the next ring.</summary>
    public const string ActionRing = "at.erinnerfant.app.action.ALARM_RING";

    /// <summary>Action of the "Schlummern" answer.</summary>
    public const string ActionSnooze = "at.erinnerfant.app.action.ALARM_SNOOZE";

    /// <summary>Action of the "Ausschalten" answer.</summary>
    public const string ActionDismiss = "at.erinnerfant.app.action.ALARM_DISMISS";

    /// <summary>Request code of the status bar's next-alarm intent.</summary>
    internal const int ShowRequestCode = 41_310;

    /// <summary>Request code of the alarm screen intent.</summary>
    internal const int ScreenRequestCode = 41_311;

    private const string AlarmIdsExtra = "at.erinnerfant.app.extra.ALARM_IDS";
    private const int RingRequestCode = 41_312;
    private const int SnoozeRequestCode = 41_313;
    private const int DismissRequestCode = 41_314;

    private static readonly TimeSpan WakeLockTimeout = TimeSpan.FromSeconds(20);

    /// <summary>Creates the intent the alarm manager sends for the next ring.</summary>
    internal static PendingIntent CreateRingIntent(Context context) => PendingIntent.GetBroadcast(
        context,
        RingRequestCode,
        new Intent(context, typeof(AlarmReceiver)).SetAction(ActionRing),
        PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

    /// <summary>Creates the intent of a "Schlummern" or "Ausschalten" button.</summary>
    internal static PendingIntent CreateAnswerIntent(Context context, string action, IReadOnlyList<Guid> alarmIds) => PendingIntent.GetBroadcast(
        context,
        action == ActionSnooze ? SnoozeRequestCode : DismissRequestCode,
        WithAlarmIds(new Intent(context, typeof(AlarmReceiver)).SetAction(action)!, alarmIds),
        PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

    /// <summary>Adds the alarm ids to an intent.</summary>
    internal static Intent WithAlarmIds(Intent intent, IReadOnlyList<Guid> alarmIds) =>
        intent.PutExtra(AlarmIdsExtra, alarmIds.Select(id => id.ToString()).ToArray())!;

    /// <summary>Reads the alarm ids of an intent.</summary>
    internal static IReadOnlyList<Guid> ReadAlarmIds(Intent? intent) =>
        (intent?.GetStringArrayExtra(AlarmIdsExtra) ?? [])
            .Select(text => Guid.TryParse(text, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .ToList();

    /// <summary>Answers the ringing alarms: stops the sound and snoozes or turns them off.</summary>
    internal static async Task AnswerAsync(Context context, IReadOnlyList<Guid> alarmIds, bool snooze)
    {
        AlarmRinging.Stop(context);
        if (IPlatformApplication.Current?.Services.GetService<IAlarmService>() is not { } alarms)
        {
            return;
        }

        foreach (var id in alarmIds)
        {
            if (snooze)
            {
                await alarms.SnoozeAsync(id).ConfigureAwait(false);
            }
            else
            {
                await alarms.DismissAsync(id).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
        {
            return;
        }

        var pending = GoAsync();
        _ = RunAsync(context, intent, pending);
    }

    private static async Task RunAsync(Context context, Intent intent, PendingResult? pending)
    {
        var logger = IPlatformApplication.Current?.Services.GetService<ILogger<AlarmReceiver>>();
        using var wakeLock = AcquireWakeLock(context);
        try
        {
            switch (intent.Action)
            {
                case ActionRing:
                    await RingAsync(context).ConfigureAwait(false);
                    break;
                case ActionSnooze:
                    await AnswerAsync(context, ReadAlarmIds(intent), snooze: true).ConfigureAwait(false);
                    break;
                case ActionDismiss:
                    await AnswerAsync(context, ReadAlarmIds(intent), snooze: false).ConfigureAwait(false);
                    break;
            }
        }
        catch (Exception ex)
        {
            // Never crash the process from a broadcast.
            logger?.LogError(ex, "Handling the alarm intent {Action} failed", intent.Action);
        }
        finally
        {
            ReleaseWakeLock(wakeLock, logger);
            pending?.Finish();
        }
    }

    private static async Task RingAsync(Context context)
    {
        if (IPlatformApplication.Current?.Services.GetService<IAlarmService>() is not { } alarms)
        {
            return;
        }

        var ringing = await alarms.RingDueAsync().ConfigureAwait(false);
        if (ringing.Count == 0)
        {
            return;
        }

        var first = ringing[0];
        var timeText = new TimeOnly(first.Hour, first.Minute).ToString("t", CultureInfo.CurrentCulture);
        AlarmRinging.Start(context, ringing.Select(a => a.Id).ToList(), timeText);
    }

    private static PowerManager.WakeLock? AcquireWakeLock(Context context)
    {
        if (context.GetSystemService(Context.PowerService) is not PowerManager power)
        {
            return null;
        }

        var wakeLock = power.NewWakeLock(WakeLockFlags.Partial, "Erinnerfant:Alarm");
        wakeLock?.SetReferenceCounted(false);
        wakeLock?.Acquire((long)WakeLockTimeout.TotalMilliseconds);
        return wakeLock;
    }

    private static void ReleaseWakeLock(PowerManager.WakeLock? wakeLock, ILogger? logger)
    {
        try
        {
            if (wakeLock?.IsHeld == true)
            {
                wakeLock.Release();
            }
        }
        catch (Java.Lang.Exception ex)
        {
            logger?.LogWarning(ex, "Releasing the alarm wake lock failed");
        }
    }
}
