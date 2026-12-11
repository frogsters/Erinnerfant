using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of the picture puzzle (issues #26, #27): creates concrete rounds from the fixed level table and a
/// photo of the data pool, and restores kept games.
/// </summary>
public interface IImagePuzzleEngine
{
    /// <summary>Creates a new shuffled round.</summary>
    /// <param name="level">The level, from 1 to <see cref="ImagePuzzleLevelCatalog.MaxLevel"/>.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<ImagePuzzleRound> CreateRoundAsync(int level, CancellationToken cancellationToken = default);

    /// <summary>Restores the round of a kept game.</summary>
    /// <param name="session">A kept picture puzzle game.</param>
    /// <exception cref="FormatException">The kept game is damaged.</exception>
    ImagePuzzleRound Restore(GameSession session);
}
