using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Shows the "Worum ging es?" notification in its own high-importance channel. Notification and action
/// button open <see cref="MainActivity"/> with <see cref="CallNoteLaunch.Action"/>, which opens the call
/// note page with voice input ready.
/// </summary>
public sealed class AndroidCallNotificationService : ICallNotificationService
{
    private const string ChannelId = "call_notes";

    private readonly ILogger<AndroidCallNotificationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallNotificationService"/> class.
    /// </summary>
    public AndroidCallNotificationService(ILogger<AndroidCallNotificationService> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    private static NotificationManagerCompat Manager =>
        NotificationManagerCompat.From(AppContext) ?? throw new InvalidOperationException("The notification manager is unavailable.");

    /// <inheritdoc />
    public bool CanNotify =>
        (!OperatingSystem.IsAndroidVersionAtLeast(33)
            || ContextCompat.CheckSelfPermission(AppContext, Manifest.Permission.PostNotifications) == Permission.Granted)
        && Manager.AreNotificationsEnabled();

    /// <inheritdoc />
    public Task ShowCallNoteRequestAsync(CallRecord call, string callerName)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (!CanNotify)
        {
            _logger.LogInformation("Notification for call {CallRecordId} skipped: notifications are not allowed", call.Id);
            return Task.CompletedTask;
        }

        EnsureChannel();

        var intent = new Intent(AppContext, typeof(MainActivity))
            .SetAction(CallNoteLaunch.Action)!
            .PutExtra(CallNoteLaunch.CallRecordIdExtra, call.Id.ToString())!
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        var openNote = PendingIntent.GetActivity(
            AppContext,
            GetNotificationId(call.Id),
            intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var title = string.Format(AppResources.CallNotificationTitleFormat, callerName);
        var text = string.Format(AppResources.CallNotificationTextFormat, CallDurationFormatter.Format(call.DurationSeconds));
        var notification = new NotificationCompat.Builder(AppContext, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_call_note)!
            .SetContentTitle(title)!
            .SetContentText(text)!
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(text))!
            .SetPriority(NotificationCompat.PriorityHigh)!
            .SetCategory(NotificationCompat.CategoryReminder)!
            .SetAutoCancel(true)!
            .SetContentIntent(openNote)!
            .AddAction(Resource.Drawable.ic_stat_call_note, AppResources.CallNoteAskButton, openNote)!
            .Build()!;

        Manager.Notify(GetNotificationId(call.Id), notification);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Cancel(Guid callRecordId) =>
        Manager.Cancel(GetNotificationId(callRecordId));

    // Stable across processes, so the app can remove a notification posted by the background job.
    private static int GetNotificationId(Guid callRecordId) => BitConverter.ToInt32(callRecordId.ToByteArray(), 0);

    private static void EnsureChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, AppResources.CallNotificationChannelName, NotificationImportance.High)
        {
            Description = AppResources.CallNotificationChannelDescription
        };
        Manager.CreateNotificationChannel(channel);
    }
}
