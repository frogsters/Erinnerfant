using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Notifications;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Cards;

/// <summary>
/// <see cref="ICardAlertService"/> on Android: the elephant trumpet of <see cref="IAppTonePlayer"/> in the foreground, and
/// in the background a notification in the dedicated high-importance channel <see cref="ChannelId"/> with the same tone
/// and vibration (issues #24, #33).
/// </summary>
public sealed class AndroidCardAlertService : ICardAlertService
{
    /// <summary>Id of the notification channel of the proactive cards.</summary>
    /// <remarks>Versioned, as Android keeps the sound of an existing channel; v2 carries the elephant trumpet (issue #33).</remarks>
    public const string ChannelId = "proactive_cards_v2";

    private const string LegacyChannelId = "proactive_cards";

    private static readonly long[] VibrationPattern = [0, 600, 250, 600];

    private readonly IAppTonePlayer _tones;
    private readonly ILogger<AndroidCardAlertService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCardAlertService"/> class.
    /// </summary>
    public AndroidCardAlertService(IAppTonePlayer tones, ILogger<AndroidCardAlertService> logger)
    {
        _tones = tones;
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    private static NotificationManagerCompat Manager =>
        NotificationManagerCompat.From(AppContext) ?? throw new InvalidOperationException("The notification manager is unavailable.");

    /// <inheritdoc />
    public bool IsAppInForeground
    {
        get
        {
            var state = new ActivityManager.RunningAppProcessInfo();
            ActivityManager.GetMyMemoryState(state);
            var power = AppContext.GetSystemService(Context.PowerService) as PowerManager;
            var keyguard = AppContext.GetSystemService(Context.KeyguardService) as KeyguardManager;
            return CardAlertForegroundPolicy.IsAppInForeground(
                state.Importance == Importance.Foreground,
                power?.IsInteractive ?? true,
                keyguard?.IsKeyguardLocked ?? false);
        }
    }

    /// <inheritdoc />
    public async Task PlayToneAsync(CancellationToken cancellationToken = default)
    {
        var result = await _tones.PlayStartToneAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogDebug("Card tone: {Result}", result);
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
            .SetSound(AndroidAppTone.Uri)!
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
        AndroidAppTone.ApplyTo(channel);
        channel.EnableVibration(true);
        channel.SetVibrationPattern(VibrationPattern);
        Manager.CreateNotificationChannel(channel);
        Manager.DeleteNotificationChannel(LegacyChannelId);
    }
}
