using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the main user's <see cref="ScoreEntry"/> and <see cref="GameAbortEntry"/> history (issue #26).
/// Entries are never deleted; the admin only flags them as excluded.
/// </summary>
public interface IScoreRepository
{
    /// <summary>Stores a new score.</summary>
    Task AddScoreAsync(ScoreEntry entry);

    /// <summary>Stores a new abort.</summary>
    Task AddAbortAsync(GameAbortEntry entry);

    /// <summary>Gets the scores recorded since <paramref name="fromUtc"/>, oldest first.</summary>
    /// <param name="fromUtc">The earliest moment, in UTC.</param>
    /// <param name="quizType">Only the scores of this game, or <c>null</c> for every source.</param>
    /// <param name="includeExcluded">Whether scores the admin excluded are returned too, e.g. for the statistics.</param>
    Task<IReadOnlyList<ScoreEntry>> GetScoresAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false);

    /// <summary>Gets the latest valid scores of one game, newest first.</summary>
    /// <param name="quizType">The game.</param>
    /// <param name="count">The maximum number of scores.</param>
    Task<IReadOnlyList<ScoreEntry>> GetLatestScoresAsync(QuizType quizType, int count);

    /// <summary>Gets the aborts recorded since <paramref name="fromUtc"/>, oldest first.</summary>
    /// <param name="fromUtc">The earliest moment, in UTC.</param>
    /// <param name="quizType">Only the aborts of this game, or <c>null</c> for all.</param>
    /// <param name="includeExcluded">Whether aborts the admin excluded are returned too.</param>
    Task<IReadOnlyList<GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false);

    /// <summary>Sets the soft-exclude flag of a score; unknown ids are ignored.</summary>
    /// <returns><c>true</c> if the score exists.</returns>
    Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded);
}
