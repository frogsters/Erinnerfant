namespace Erinnerfant.Services.Quiz;

/// <summary>
/// A source of photos for the picture puzzle, e.g. the central photo pool (issue #34). Contact photos are never used:
/// they are far too small to be cut into pieces. Every registered provider adds its photos to the choice of the
/// <see cref="PuzzlePhotoSource"/>.
/// </summary>
public interface IPuzzlePhotoCandidateProvider
{
    /// <summary>
    /// Gets the photos this source offers, newest own photos first; each reaches <see cref="PhotoSize.MinimumPuzzleSide"/>
    /// on both sides.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<PuzzlePhoto>> GetCandidatesAsync(CancellationToken cancellationToken = default);
}
