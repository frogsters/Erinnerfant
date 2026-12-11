using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The scoring engine of the training system (issue #26): the only component writing score entries, strictly in the
/// mandatory schema with dimension, source, difficulty and the moment with its hour of day. It applies the plausibility
/// filter as a soft flag, keeps the personal bests and tracks the main user's aborts. Guests are never scored.
/// </summary>
public interface IScoringEngine
{
    /// <summary>Records a finished or timed-out round.</summary>
    /// <param name="result">The round.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<QuizRoundOutcome> RecordRoundAsync(QuizRoundResult result, CancellationToken cancellationToken = default);

    /// <summary>Records a game the player ended early; guest aborts are ignored.</summary>
    /// <param name="abort">The ended game.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns><c>true</c> if the abort was tracked.</returns>
    Task<bool> RecordAbortAsync(QuizAbort abort, CancellationToken cancellationToken = default);

    /// <summary>Gets the main user's personal best of a game, or <c>null</c> before the first finished round.</summary>
    /// <param name="quizType">The game.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<QuizHighScore?> GetPersonalBestAsync(QuizType quizType, CancellationToken cancellationToken = default);
}
