using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Erinnerfant.Resources.Strings;
using Person = AndroidX.Core.App.Person;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// The notifications of the own call screen (issue #97): a call-style notification with a full-screen intent for a ringing
/// call, which wakes the device and shows the call screen over the lock screen, and a quiet notification while a call runs,
/// which leads back to the call screen. Telecom plays the ringtone and vibrates, so the channel stays silent.
/// </summary>
internal static class AndroidInCallNotifier
{
    private const string ChannelId = "calls";
    private const int NotificationId = 9_701;
    private const int ScreenRequestCode = 9_702;
    private const int AnswerRequestCode = 9_703;
    private const int RejectRequestCode = 9_704;
    private const int HangUpRequestCode = 9_705;

    /// <summary>Shows the notification of a ringing call.</summary>
    /// <returns><c>true</c> if notifications may be shown; otherwise the caller opens the call screen itself.</returns>
    public static bool ShowIncoming(Context context, string callerName)
    {
        if (!AndroidNotificationPermission.CanNotify(context))
        {
            return false;
        }

        EnsureChannel(context);
        var screen = CreateScreenIntent(context);
        var caller = new Person.Builder().SetName(callerName)!.SetImportant(true)!.Build()!;
        var notification = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_call_note)!
            .SetContentTitle(AppResources.InCallStatusIncoming)!
            .SetContentText(callerName)!
            .SetCategory(NotificationCompat.CategoryCall)!
            .SetPriority(NotificationCompat.PriorityMax)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetOngoing(true)!
            .SetAutoCancel(false)!
            .SetContentIntent(screen)!
            .SetFullScreenIntent(screen, true)!
            .SetStyle(NotificationCompat.CallStyle.ForIncomingCall(
                caller,
                InCallActionReceiver.CreatePendingIntent(context, InCallActionReceiver.ActionReject, RejectRequestCode),
                InCallActionReceiver.CreatePendingIntent(context, InCallActionReceiver.ActionAnswer, AnswerRequestCode)))!
            .Build()!;
        NotificationManagerCompat.From(context)?.Notify(NotificationId, notification);
        return true;
    }

    /// <summary>Shows the notification of a running call, with a button to hang up.</summary>
    public static void ShowOngoing(Context context, string callerName)
    {
        if (!AndroidNotificationPermission.CanNotify(context))
        {
            return;
        }

        EnsureChannel(context);
        var notification = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_call_note)!
            .SetContentTitle(AppResources.InCallNotificationOngoingTitle)!
            .SetContentText(callerName)!
            .SetCategory(NotificationCompat.CategoryCall)!
            .SetPriority(NotificationCompat.PriorityLow)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetOngoing(true)!
            .SetOnlyAlertOnce(true)!
            .SetContentIntent(CreateScreenIntent(context))!
            .AddAction(0, AppResources.InCallHangUp, InCallActionReceiver.CreatePendingIntent(context, InCallActionReceiver.ActionHangUp, HangUpRequestCode))!
            .Build()!;
        NotificationManagerCompat.From(context)?.Notify(NotificationId, notification);
    }

    /// <summary>Removes the call notification.</summary>
    public static void Cancel(Context context) => NotificationManagerCompat.From(context)?.Cancel(NotificationId);

    private static PendingIntent CreateScreenIntent(Context context) =>
        PendingIntent.GetActivity(
            context,
            ScreenRequestCode,
            InCallActivity.CreateIntent(context),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

    private static void EnsureChannel(Context context)
    {
        if (context.GetSystemService(Context.NotificationService) is not NotificationManager manager
            || manager.GetNotificationChannel(ChannelId) is not null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, AppResources.InCallChannelName, NotificationImportance.High)
        {
            Description = AppResources.InCallChannelDescription,
            LockscreenVisibility = NotificationVisibility.Public
        };
        channel.SetSound(null, null);
        channel.EnableVibration(false);
        manager.CreateNotificationChannel(channel);
    }
}
