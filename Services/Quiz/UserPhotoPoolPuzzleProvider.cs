using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Photos;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// <see cref="IPuzzlePhotoCandidateProvider"/> offering the own photos of the central photo pool that reach the puzzle
/// minimum size, newest first, filled up with the bundled placeholder scenes (issue #34).
/// </summary>
public sealed class UserPhotoPoolPuzzleProvider : IPuzzlePhotoCandidateProvider
{
    private readonly IUserPhotoPoolService _pool;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserPhotoPoolPuzzleProvider"/> class.
    /// </summary>
    public UserPhotoPoolPuzzleProvider(IUserPhotoPoolService pool)
    {
        _pool = pool;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PuzzlePhoto>> GetCandidatesAsync(CancellationToken cancellationToken = default)
    {
        var request = new OwnPhotoRequest(BundledPhotos.PlaceholderPhotos.Count, PhotoSize.MinimumPuzzleSide);
        var photos = await _pool.GetOwnPhotosAsync(request, cancellationToken).ConfigureAwait(false);
        return photos
            .Where(p => p.Kind is PoolPhotoKind.OwnPhoto or PoolPhotoKind.PlaceholderPhoto)
            .Select(p => new PuzzlePhoto(p.Source, p.Kind == PoolPhotoKind.OwnPhoto ? PuzzlePhotoKind.DiaryPhoto : PuzzlePhotoKind.BuiltIn, p.Caption))
            .ToList();
    }
}
