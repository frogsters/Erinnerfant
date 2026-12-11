using Android.App;
using Android.Content;
using Android.Media;
using AndroidX.Core.App;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Cards;

/// <summary>
/// <see cref="ICardAlertService"/> on Android: the deep tone of <c>Resources/raw/card_alert.wav</c> at full player
/// volume in the foreground, and in the background a notification in the dedicated high-importance channel
/// <see cref="ChannelId"/> with the same tone and vibration.
/// </summary>
public sealed class AndroidCardAlertService : ICardAlertService
{
    /// <summary>Id of the notification channel of the proactive cards.</summary>
    public const string ChannelId = "proactive_cards";

    private static readonly long[] VibrationPattern = [0, 600, 250, 600];

    private readonly ILogger<AndroidCardAlertService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCardAlertService"/> class.
    /// </summary>
    public AndroidCardAlertService(ILogger<AndroidCardAlertService> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    private static NotificationManagerCompat Manager =>
        NotificationManagerCompat.From(AppContext) ?? throw new InvalidOperationException("The notification manager is unavailable.");

    private static AndroidUri ToneUri =>
        AndroidUri.Parse($"{ContentResolver.SchemeAndroidResource}://{AppContext.PackageName}/{Resource.Raw.card_alert}")!;

    private static AudioAttributes ToneAttributes => new AudioAttributes.Builder()
        .SetUsage(AudioUsageKind.Notification)!
        .SetContentType(AudioContentType.Sonification)!
        .Build()!;

    /// <inheritdoc />
    public bool IsAppInForeground
    {
        get
        {
            var state = new ActivityManager.RunningAppProcessInfo();
            ActivityManager.GetMyMemoryState(state);
            return state.Importance == Importance.Foreground;
        }
    }

    /// <inheritdoc />
    public Task PlayToneAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sessionId = ((AudioManager?)AppContext.GetSystemService(Context.AudioService))?.GenerateAudioSessionId() ?? 0;
        var player = MediaPlayer.Create(AppContext, Resource.Raw.card_alert, ToneAttributes, sessionId);
        if (player is null)
        {
            _logger.LogWarning("The card tone could not be prepared");
            return Task.CompletedTask;
        }

        player.SetVolume(1f, 1f);
        player.Completion += (_, _) => player.Release();
        player.Start();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ShowNotificationAsync(ProactiveCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (!AndroidNotificationPermission.CanNotify(AppContext))
        {
            _logger.LogInformation("Notification for card {CardId} skipped: notifications are not allowed", card.Id);
            return Task.CompletedTask;
        }

        EnsureChannel();

        var intent = new Intent(AppContext, typeof(MainActivity))
            .SetAction(Intent.ActionMain)!
            .AddCategory(Intent.CategoryLauncher)!
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
        var open = PendingIntent.GetActivity(
            AppContext,
            GetNotificationId(card.Id),
            intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        // Sound and vibration on the builder only apply before Android 8; from then on the channel decides.
        var notification = new NotificationCompat.Builder(AppContext, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_card)!
            .SetContentTitle(card.Title)!
            .SetContentText(card.ShortText)!
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(card.ShortText))!
            .SetPriority(NotificationCompat.PriorityMax)!
            .SetCategory(NotificationCompat.CategoryReminder)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetSound(ToneUri)!
            .SetVibrate(VibrationPattern)!
            .SetAutoCancel(true)!
            .SetContentIntent(open)!
            .Build()!;

        Manager.Notify(GetNotificationId(card.Id), notification);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void CancelNotification(Guid cardId) => Manager.Cancel(GetNotificationId(cardId));

    // Stable across processes, so the app can remove a notification posted by a background worker.
    private static int GetNotificationId(Guid cardId) => BitConverter.ToInt32(cardId.ToByteArray(), 0);

    private static void EnsureChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, AppResources.CardNotificationChannelName, NotificationImportance.High)
        {
            Description = AppResources.CardNotificationChannelDescription,
            LockscreenVisibility = NotificationVisibility.Public
        };
        channel.SetSound(ToneUri, ToneAttributes);
        channel.EnableVibration(true);
        channel.SetVibrationPattern(VibrationPattern);
        Manager.CreateNotificationChannel(channel);
    }
}
