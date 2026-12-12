namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of "Klangfolge" (Simon-Says, issues #26, #46): creates the deterministic rounds of the fixed level
/// table.
/// </summary>
public interface ISimonSaysEngine
{
    /// <summary>Creates the round of a level; every round of the same level has the same sequences.</summary>
    /// <param name="level">The level, from 1 to <see cref="SimonSaysLevelCatalog.MaxLevel"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    SimonSaysRound CreateRound(int level);
}
