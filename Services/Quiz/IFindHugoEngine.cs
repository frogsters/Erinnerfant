using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of "Finde Hugo" (issues #26, #28): creates concrete rounds from the fixed level table and the contact
/// photos of the central photo pool, and restores kept games.
/// </summary>
public interface IFindHugoEngine
{
    /// <summary>Creates a new shuffled round.</summary>
    /// <param name="level">The level, from 1 to <see cref="FindHugoLevelCatalog.MaxLevel"/>.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<FindHugoRound> CreateRoundAsync(int level, CancellationToken cancellationToken = default);

    /// <summary>Restores the round of a kept game.</summary>
    /// <param name="session">A kept "Finde Hugo" game.</param>
    /// <exception cref="FormatException">The kept game is damaged.</exception>
    FindHugoRound Restore(GameSession session);
}
