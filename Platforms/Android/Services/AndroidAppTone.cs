using Android.App;
using Android.Content;
using Android.Media;
using Erinnerfant.Services.Notifications;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// The elephant trumpet of <c>Resources/raw/elephant_trumpet.wav</c> (issue #33), shared by all notification channels
/// and the in-app tone. Android keeps the sound of a channel once created, so channels carrying it have versioned ids.
/// </summary>
internal static class AndroidAppTone
{
    /// <summary>Gets the sound of the notification channels.</summary>
    public static AndroidUri Uri =>
        AndroidUri.Parse($"{ContentResolver.SchemeAndroidResource}://{AndroidApplication.Context.PackageName}/{Resource.Raw.elephant_trumpet}")!;

    /// <summary>Gets the audio attributes: a notification sound, so the system volume, silent mode and do-not-disturb apply.</summary>
    public static AudioAttributes Attributes => new AudioAttributes.Builder()
        .SetUsage(AudioUsageKind.Notification)!
        .SetContentType(AudioContentType.Sonification)!
        .Build()!;

    /// <summary>Gets the soft chime of the gentle impulses (issue #37), <c>Resources/raw/soft_chime.wav</c>.</summary>
    public static AndroidUri SoftChimeUri =>
        AndroidUri.Parse($"{ContentResolver.SchemeAndroidResource}://{AndroidApplication.Context.PackageName}/{Resource.Raw.soft_chime}")!;

    /// <summary>Gives <paramref name="channel"/> the elephant trumpet.</summary>
    public static void ApplyTo(NotificationChannel channel) => channel.SetSound(Uri, Attributes);

    /// <summary>Gets a value indicating whether the device is muted, on vibration or in do-not-disturb mode.</summary>
    public static bool IsSilenced(Context context)
    {
        var audio = (AudioManager?)context.GetSystemService(Context.AudioService);
        if (audio is not null && audio.RingerMode != RingerMode.Normal)
        {
            return true;
        }

        var notifications = (NotificationManager?)context.GetSystemService(Context.NotificationService);
        return notifications is not null && notifications.CurrentInterruptionFilter != InterruptionFilter.All;
    }
}

/// <summary><see cref="IAppTonePlayer"/> playing <see cref="AndroidAppTone"/> as a notification sound.</summary>
public sealed class AndroidAppTonePlayer : IAppTonePlayer
{
    private readonly ILogger<AndroidAppTonePlayer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppTonePlayer"/> class.
    /// </summary>
    public AndroidAppTonePlayer(ILogger<AndroidAppTonePlayer> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<AppTonePlayResult> PlayStartToneAsync(CancellationToken cancellationToken = default) =>
        PlayAsync(Resource.Raw.elephant_trumpet, cancellationToken);

    /// <inheritdoc />
    public Task<AppTonePlayResult> PlaySoftChimeAsync(CancellationToken cancellationToken = default) =>
        PlayAsync(Resource.Raw.soft_chime, cancellationToken);

    /// <inheritdoc />
    public Task<AppTonePlayResult> PlaySadToneAsync(CancellationToken cancellationToken = default) =>
        PlayAsync(Resource.Raw.elephant_sad, cancellationToken);

    private Task<AppTonePlayResult> PlayAsync(int resourceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = AndroidApplication.Context;
        try
        {
            if (AndroidAppTone.IsSilenced(context))
            {
                _logger.LogInformation("Start tone skipped: the device is silenced");
                return Task.FromResult(AppTonePlayResult.Silenced);
            }

            var sessionId = ((AudioManager?)context.GetSystemService(Context.AudioService))?.GenerateAudioSessionId() ?? 0;
            var player = MediaPlayer.Create(context, resourceId, AndroidAppTone.Attributes, sessionId);
            if (player is null)
            {
                _logger.LogWarning("The start tone could not be prepared");
                return Task.FromResult(AppTonePlayResult.Failed);
            }

            player.Completion += (_, _) => player.Release();
            player.Start();
            return Task.FromResult(AppTonePlayResult.Played);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Playing the start tone failed");
            return Task.FromResult(AppTonePlayResult.Failed);
        }
    }
}
