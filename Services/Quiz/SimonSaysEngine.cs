namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="ISimonSaysEngine"/> on the fixed level table.</summary>
public sealed class SimonSaysEngine : ISimonSaysEngine
{
    /// <inheritdoc />
    public SimonSaysRound CreateRound(int level) => SimonSaysRound.Create(SimonSaysLevelCatalog.Get(level));
}
