using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the admin's control over the adaptive engine, one record per game (issue #26 section 6).
/// </summary>
public interface IQuizControlRepository
{
    /// <summary>Gets the control of a game; a game without a record is adaptive and not paused.</summary>
    Task<QuizControl> GetAsync(QuizType quizType);

    /// <summary>Inserts or replaces the control of a game.</summary>
    Task SaveAsync(QuizControl control);
}
