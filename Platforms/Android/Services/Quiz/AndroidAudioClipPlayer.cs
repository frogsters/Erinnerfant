using Android.Media;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Quiz;

/// <summary>Plays game sound clips with <see cref="MediaPlayer"/> as game audio, so the media volume applies.</summary>
public sealed class AndroidAudioClipPlayer : IAudioClipPlayer
{
    private readonly ILogger<AndroidAudioClipPlayer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAudioClipPlayer"/> class.
    /// </summary>
    public AndroidAudioClipPlayer(ILogger<AndroidAudioClipPlayer> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(file))
        {
            return false;
        }

        var player = new MediaPlayer();
        try
        {
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            player.SetAudioAttributes(new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Game)!
                .SetContentType(AudioContentType.Sonification)!
                .Build()!);
            player.SetDataSource(file);
            player.Completion += (_, _) => done.TrySetResult(true);
            player.Error += (_, _) => done.TrySetResult(false);
            player.Prepare();
            player.Start();
            await using (cancellationToken.Register(() => done.TrySetResult(false)))
            {
                return await done.Task.ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or IOException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Playing a game sound failed");
            return false;
        }
        finally
        {
            player.Release();
            player.Dispose();
        }
    }
}
