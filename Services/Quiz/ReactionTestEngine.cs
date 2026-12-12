namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="IReactionTestEngine"/> on the fixed level table.</summary>
public sealed class ReactionTestEngine : IReactionTestEngine
{
    /// <inheritdoc />
    public ReactionTestRound CreateRound(int level) => ReactionTestRound.Create(ReactionTestLevelCatalog.Get(level));
}
