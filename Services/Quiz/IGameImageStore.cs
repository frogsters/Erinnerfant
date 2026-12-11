using Erinnerfant.Models.Photos;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Provides the images of the games as local files, so a puzzle photo cut into many pieces is decoded from one file and
/// a contact photo that is no longer readable falls back to a built-in photo.
/// </summary>
public interface IGameImageStore
{
    /// <summary>Gets the local file of a puzzle photo, or of a built-in photo if it cannot be read.</summary>
    /// <param name="photo">The photo of the round.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the local file of a photo of the central photo pool at any size, e.g. a contact photo or comic portrait of
    /// "Finde Hugo", or <c>null</c> if it cannot be read.
    /// </summary>
    /// <param name="photo">The photo of the pool.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> GetPoolPhotoFileAsync(PoolPhoto photo, CancellationToken cancellationToken = default);

    /// <summary>Gets the local file of a bundled illustration, see <see cref="GameArt"/>, or <c>null</c> if it is missing.</summary>
    /// <param name="assetName">The asset name, e.g. <see cref="GameArt.ImagePuzzleTile"/>.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> GetArtFileAsync(string assetName, CancellationToken cancellationToken = default);
}
