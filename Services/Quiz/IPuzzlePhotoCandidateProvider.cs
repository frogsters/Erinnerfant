namespace Erinnerfant.Services.Quiz;

/// <summary>
/// A source of own photos for the picture puzzle, e.g. the diary or the gallery. Contact photos are never offered: they
/// are far too small to be cut into pieces. Every registered provider adds its photos to the pool of the
/// <see cref="PuzzlePhotoSource"/>, which still checks their size.
/// </summary>
public interface IPuzzlePhotoCandidateProvider
{
    /// <summary>Gets the photos this source offers; they are not checked for their size yet.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<PuzzlePhoto>> GetCandidatesAsync(CancellationToken cancellationToken = default);
}
