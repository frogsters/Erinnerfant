using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Matching;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The engine of the "Durchgerüttelt" (issue #35): deals rounds with due profile questions and everyday questions, evaluates
/// every answer with the central <see cref="IMatchingService"/>, keeps profile answers of the main user only and
/// records the silent profile stability and distraction resistance.
/// </summary>
public interface IDiceQuizEngine
{
    /// <summary>Deals a new round.</summary>
    /// <param name="level">The level, from 1 to <see cref="DiceQuizLevelCatalog.MaxLevel"/>; it also decides the stimulus mode.</param>
    /// <param name="player">Who plays; guests only get everyday questions.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<DiceQuizRound> CreateRoundAsync(int level, PlayerKind player, CancellationToken cancellationToken = default);

    /// <summary>Restores a kept round.</summary>
    /// <exception cref="FormatException">The kept game is damaged.</exception>
    DiceQuizRound Restore(GameSession session);

    /// <summary>Answers the current intermediate question and moves on; <c>null</c> skips it.</summary>
    Task<DiceQuizAnswerFeedback> AnswerQuestionAsync(DiceQuizRound round, string? input, PlayerKind player, CancellationToken cancellationToken = default);

    /// <summary>Evaluates the answer to the core question.</summary>
    Task<ListMatchResult> EvaluateRecallAsync(DiceQuizRound round, string? input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the items of the round's mode that an answer names, e.g. the animals a player tapped or said. Deterministic,
    /// without the AI fallback; negated or unknown mentions are left out.
    /// </summary>
    /// <param name="round">The round.</param>
    /// <param name="input">The answer to the core question.</param>
    IReadOnlyList<DiceQuizItem> ResolveNamedItems(DiceQuizRound round, string? input);

    /// <summary>Records the silent round measures; guests are never recorded.</summary>
    Task CompleteRoundAsync(DiceQuizRound round, PlayerKind player, ListMatchResult recall, CancellationToken cancellationToken = default);

    /// <summary>Gets the silent measures of the main user.</summary>
    Task<DiceQuizInsights> GetInsightsAsync(CancellationToken cancellationToken = default);
}
