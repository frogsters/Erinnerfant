namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of the Stroop test "Startampel" (issues #26, #45): creates the deterministic rounds of the fixed
/// level table.
/// </summary>
public interface IStroopEngine
{
    /// <summary>Creates the round of a level; every round of the same level has the same tasks.</summary>
    /// <param name="level">The level, from 1 to <see cref="StroopLevelCatalog.MaxLevel"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    StroopRound CreateRound(int level);
}
