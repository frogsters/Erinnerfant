using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the main user's personal bests, one per game (issue #27).
/// </summary>
public interface IQuizHighScoreRepository
{
    /// <summary>Gets the personal best of a game, or <c>null</c> before the first finished round.</summary>
    Task<QuizHighScore?> GetAsync(QuizType quizType);

    /// <summary>Inserts or replaces the personal best of a game.</summary>
    Task SaveAsync(QuizHighScore highScore);
}
