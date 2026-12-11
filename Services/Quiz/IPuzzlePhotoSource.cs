namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Picks the photo of a picture puzzle round from the shared data pool (issue #19): a random contact photo (#18), or a
/// built-in photo while there are none, so the puzzle is playable right away.
/// </summary>
public interface IPuzzlePhotoSource
{
    /// <summary>Picks a photo for a new round.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default);
}
