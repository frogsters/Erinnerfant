namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of the reaction test "Blitzschnell" (issues #26, #47): creates the deterministic rounds of the fixed
/// level table. It has its own trials and does not use a shared question source.
/// </summary>
public interface IReactionTestEngine
{
    /// <summary>Creates the round of a level; every round of the same level has the same trials.</summary>
    /// <param name="level">The level, from 1 to <see cref="ReactionTestLevelCatalog.MaxLevel"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    ReactionTestRound CreateRound(int level);
}
