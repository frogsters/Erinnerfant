using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Speech;

namespace Erinnerfant.Tests;

internal sealed class FakeGameImageStore : IGameImageStore
{
    public Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default) =>
        Task.FromResult("/cache/" + photo.Source);

    public Task<string?> GetArtFileAsync(string assetName, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>("/cache/" + assetName);
}

internal sealed class FakeTextToSpeechService : ITextToSpeechService
{
    public List<string> Spoken { get; } = new();

    public Task<bool> SpeakAsync(string text, CancellationToken cancellationToken = default)
    {
        Spoken.Add(text);
        return Task.FromResult(true);
    }
}
