namespace Erinnerfant.Services.Quiz;

/// <summary>Plays short sound clips of the games, e.g. the animal sounds of the "Durchgerüttelt" (issue #35).</summary>
public interface IAudioClipPlayer
{
    /// <summary>Plays a local sound file to the end.</summary>
    /// <param name="file">The local file.</param>
    /// <param name="cancellationToken">Token to stop playing.</param>
    /// <returns><c>true</c> if the clip was played.</returns>
    Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default);
}

/// <summary>The <see cref="IAudioClipPlayer"/> of platforms without clip playback; the captions are shown instead.</summary>
public sealed class UnsupportedAudioClipPlayer : IAudioClipPlayer
{
    /// <inheritdoc />
    public Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
