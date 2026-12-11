using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Speech;

namespace Erinnerfant.Tests;

internal sealed class FakeGameImageStore : IGameImageStore
{
    public Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default) =>
        Task.FromResult("/cache/" + photo.Source);

    public HashSet<string> Unreadable { get; } = new(StringComparer.Ordinal);

    public Task<string?> GetPoolPhotoFileAsync(PoolPhoto photo, CancellationToken cancellationToken = default) =>
        Task.FromResult(Unreadable.Contains(photo.Source) ? null : "/cache/" + photo.Source);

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

internal sealed class FakeImageSizeReader : IImageSizeReader
{
    public Dictionary<string, PhotoSize> Sizes { get; } = new(StringComparer.Ordinal);

    public List<string> Reads { get; } = [];

    public Task<PhotoSize?> ReadAsync(string source, CancellationToken cancellationToken = default)
    {
        Reads.Add(source);
        return Task.FromResult(Sizes.TryGetValue(source, out var size) ? size : (PhotoSize?)null);
    }
}

internal sealed class FakePuzzlePhotoProvider(params PuzzlePhoto[] photos) : IPuzzlePhotoCandidateProvider
{
    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<PuzzlePhoto>> GetCandidatesAsync(CancellationToken cancellationToken = default) =>
        Failure is null ? Task.FromResult<IReadOnlyList<PuzzlePhoto>>(photos) : Task.FromException<IReadOnlyList<PuzzlePhoto>>(Failure);
}

internal sealed class FakeUserPhotoPoolService : IUserPhotoPoolService
{
    public List<PoolPhoto> Contacts { get; } = [];

    public List<ContactPhotoRequest> ContactRequests { get; } = [];

    public Task<IReadOnlyList<PoolPhoto>> GetOwnPhotosAsync(OwnPhotoRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PoolPhoto>>([]);

    public Task<IReadOnlyList<PoolPhoto>> GetContactPhotosAsync(ContactPhotoRequest request, CancellationToken cancellationToken = default)
    {
        ContactRequests.Add(request);
        var photos = Contacts.Take(request.Count).ToList();
        if (request.FillWithComicPortraits)
        {
            photos.AddRange(BundledPhotos.ComicPortraits.Take(request.Count - photos.Count)
                .Select(p => new PoolPhoto(p.Source, PoolPhotoKind.ComicPortrait, p.DisplayName)));
        }

        return Task.FromResult<IReadOnlyList<PoolPhoto>>(photos);
    }
}
