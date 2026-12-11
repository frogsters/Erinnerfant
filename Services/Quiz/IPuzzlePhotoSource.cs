namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Picks the photo of a picture puzzle round: one of the own photos (issue #19) that is large enough, or a built-in
/// photo while there is none, so the puzzle is playable right away. Contact photos are never used.
/// </summary>
public interface IPuzzlePhotoSource
{
    /// <summary>Picks a photo for a new round.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default);
}
