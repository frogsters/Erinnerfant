namespace Erinnerfant.Services.Gamification;

/// <summary>How well one activity fed the elephant within the window (issue #31).</summary>
/// <param name="Category">The activity.</param>
/// <param name="IsAvailable">
/// Whether the activity counts at all: its feature is enabled and its data could be read. Unavailable activities never
/// make the elephant hungry.
/// </param>
/// <param name="Amount">The counted amount: conversations, visits, entries or minutes.</param>
/// <param name="Target">The amount that fully feeds the elephant.</param>
public sealed record TamagotchiCategoryStatus(TamagotchiCategory Category, bool IsAvailable, double Amount, double Target)
{
    /// <summary>Gets the share of the target reached, from 0 to 1.</summary>
    public double Fill => Target <= 0 ? 1 : Math.Clamp(Amount / Target, 0, 1);

    /// <summary>Gets a value indicating whether the activity fully fed the elephant.</summary>
    public bool IsFed => IsAvailable && Fill >= 1;
}
