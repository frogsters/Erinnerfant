using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using AndroidX.Core.App;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// The ringing alarm (issue #106): an insistent notification in the alarm channel whose sound repeats until it is
/// answered, with "Schlummern" and "Ausschalten" buttons and a full-screen intent to <see cref="AlarmActivity"/>. While
/// Erinnerfant is in use, e.g. in the kiosk mode, the alarm screen is opened directly.
/// </summary>
internal static class AlarmRinging
{
    /// <summary>Id of the alarm notification channel.</summary>
    public const string ChannelId = "alarm_clock_v1";

    /// <summary>How long an unanswered alarm rings before it stops by itself.</summary>
    public static readonly TimeSpan RingDuration = TimeSpan.FromMinutes(10);

    private const int NotificationId = 41_301;

    private static readonly long[] VibrationPattern = [0, 800, 600, 800, 600];

    /// <summary>Raised when the ringing stopped, so an open alarm screen closes too.</summary>
    public static event EventHandler? Stopped;

    /// <summary>Gets the system alarm tone, or the notification tone where none is set.</summary>
    public static AndroidUri? ToneUri =>
        RingtoneManager.GetDefaultUri(RingtoneType.Alarm) ?? RingtoneManager.GetDefaultUri(RingtoneType.Notification);

    /// <summary>Gets the audio attributes of the alarm sound: alarm volume, heard in "Bitte nicht stören" when alarms are allowed.</summary>
    public static AudioAttributes ToneAttributes => new AudioAttributes.Builder()
        .SetUsage(AudioUsageKind.Alarm)!
        .SetContentType(AudioContentType.Sonification)!
        .Build()!;

    /// <summary>Starts ringing for the given alarms.</summary>
    /// <param name="context">A context.</param>
    /// <param name="alarmIds">The alarms ringing now.</param>
    /// <param name="timeText">The alarm time to show, e.g. "07:00".</param>
    public static void Start(Context context, IReadOnlyList<Guid> alarmIds, string timeText)
    {
        EnsureChannel(context);
        var screen = PendingIntent.GetActivity(
            context,
            AlarmReceiver.ScreenRequestCode,
            AlarmActivity.CreateIntent(context, alarmIds, timeText),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

        var notification = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_alarm)!
            .SetContentTitle(AppResources.AlarmRingingTitle)!
            .SetContentText(timeText)!
            .SetCategory(NotificationCompat.CategoryAlarm)!
            .SetPriority(NotificationCompat.PriorityMax)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetOngoing(true)!
            .SetAutoCancel(false)!
            .SetTimeoutAfter((long)RingDuration.TotalMilliseconds)!
            .SetContentIntent(screen)!
            .SetFullScreenIntent(screen, true)!
            .AddAction(0, AppResources.AlarmSnooze, AlarmReceiver.CreateAnswerIntent(context, AlarmReceiver.ActionSnooze, alarmIds))!
            .AddAction(0, AppResources.AlarmDismiss, AlarmReceiver.CreateAnswerIntent(context, AlarmReceiver.ActionDismiss, alarmIds))!
            .Build()!;
        notification.Flags |= NotificationFlags.Insistent;

        if (AndroidNotificationPermission.CanNotify(context))
        {
            NotificationManagerCompat.From(context)?.Notify(NotificationId, notification);
        }

        if (IsAppInForeground(context))
        {
            // A visible app may open its own screen; the full-screen intent alone shows only a banner while the device is in use.
            context.StartActivity(AlarmActivity.CreateIntent(context, alarmIds, timeText));
        }
    }

    /// <summary>Stops the sound and removes the notification; closes an open alarm screen.</summary>
    public static void Stop(Context context)
    {
        NotificationManagerCompat.From(context)?.Cancel(NotificationId);
        Stopped?.Invoke(null, EventArgs.Empty);
    }

    private static bool IsAppInForeground(Context context)
    {
        var state = new ActivityManager.RunningAppProcessInfo();
        ActivityManager.GetMyMemoryState(state);
        return CardAlertForegroundPolicy.IsAppInForeground(
            state.Importance == Importance.Foreground,
            (context.GetSystemService(Context.PowerService) as PowerManager)?.IsInteractive ?? false,
            (context.GetSystemService(Context.KeyguardService) as KeyguardManager)?.IsKeyguardLocked ?? true);
    }

    private static void EnsureChannel(Context context)
    {
        if (context.GetSystemService(Context.NotificationService) is not NotificationManager manager
            || manager.GetNotificationChannel(ChannelId) is not null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, AppResources.AlarmChannelName, NotificationImportance.High)
        {
            Description = AppResources.AlarmChannelDescription,
            LockscreenVisibility = NotificationVisibility.Public
        };
        channel.SetSound(ToneUri, ToneAttributes);
        channel.EnableVibration(true);
        channel.SetVibrationPattern(VibrationPattern);
        manager.CreateNotificationChannel(channel);
    }
}
