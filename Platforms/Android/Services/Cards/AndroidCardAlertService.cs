using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Settings;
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

    /// <summary>Id of the calm channel of the daily check-ins with a short, soft vibration (issue #37).</summary>
    public const string GentleChannelId = "gentle_impulses_v1";

    /// <summary>Id of the calm channel of the daily check-ins without vibration (issue #37).</summary>
    public const string GentleSilentChannelId = "gentle_impulses_no_vibration_v1";

    private const string LegacyChannelId = "proactive_cards";

    private static readonly long[] GentleVibrationPattern = [0, 120];

    private static readonly long[] VibrationPattern = [0, 600, 250, 600];

    private readonly IAppTonePlayer _tones;
    private readonly ISettingsService _settings;
    private readonly ILogger<AndroidCardAlertService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCardAlertService"/> class.
    /// </summary>
    public AndroidCardAlertService(IAppTonePlayer tones, ISettingsService settings, ILogger<AndroidCardAlertService> logger)
    {
        _tones = tones;
        _settings = settings;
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

        // Check-ins are invitations, never alarms: a calm channel with the soft chime instead of the trumpet (issue #37).
        var isGentle = card.CardType == ProactiveCardType.CheckIn;
        var channelId = isGentle
            ? _settings.Current.GentleHaptics ? GentleChannelId : GentleSilentChannelId
            : ChannelId;
        if (isGentle)
        {
            EnsureGentleChannels();
        }
        else
        {
            EnsureChannel();
        }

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
        var notification = new NotificationCompat.Builder(AppContext, channelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_card)!
            .SetContentTitle(card.Title)!
            .SetContentText(card.ShortText)!
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(card.ShortText))!
            .SetPriority(isGentle ? NotificationCompat.PriorityDefault : NotificationCompat.PriorityMax)!
            .SetCategory(NotificationCompat.CategoryReminder)!
            .SetVisibility(NotificationCompat.VisibilityPublic)!
            .SetSound(isGentle ? AndroidAppTone.SoftChimeUri : AndroidAppTone.Uri)!
            .SetVibrate(isGentle ? GentleVibrationPattern : VibrationPattern)!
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

    private static void EnsureGentleChannels()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        foreach (var (id, vibrate) in new[] { (GentleChannelId, true), (GentleSilentChannelId, false) })
        {
            var channel = new NotificationChannel(id, AppResources.GentleImpulseChannelName, NotificationImportance.Default)
            {
                Description = AppResources.GentleImpulseChannelDescription,
                LockscreenVisibility = NotificationVisibility.Public
            };
            channel.SetSound(AndroidAppTone.SoftChimeUri, AndroidAppTone.Attributes);
            channel.EnableVibration(vibrate);
            if (vibrate)
            {
                channel.SetVibrationPattern(GentleVibrationPattern);
            }

            Manager.CreateNotificationChannel(channel);
        }
    }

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
