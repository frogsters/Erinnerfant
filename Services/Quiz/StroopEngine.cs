namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="IStroopEngine"/> on the fixed level table.</summary>
public sealed class StroopEngine : IStroopEngine
{
    /// <inheritdoc />
    public StroopRound CreateRound(int level) => StroopRound.Create(StroopLevelCatalog.Get(level));
}
