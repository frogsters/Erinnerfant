using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of started games that can be continued (issue #27); at most one per game.
/// </summary>
public interface IGameSessionRepository
{
    /// <summary>Gets the kept game of one quiz type, or <c>null</c>.</summary>
    Task<GameSession?> GetAsync(QuizType quizType);

    /// <summary>Gets the most recently saved game of any quiz type, or <c>null</c>.</summary>
    Task<GameSession?> GetLatestAsync();

    /// <summary>Keeps <paramref name="session"/> as the only game of its quiz type.</summary>
    Task SaveAsync(GameSession session);

    /// <summary>Removes a kept game; unknown ids are ignored.</summary>
    Task DeleteAsync(Guid id);
}
