using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The adaptive engine of the training system (issue #26): reads only valid score entries and the abort warning signals
/// and decides which game is offered and at which level. Weaker cognitive dimensions are offered more often with
/// slightly rising difficulty, strong ones less often; the admin can pause it or fix a level by hand.
/// </summary>
public interface IAdaptiveEngine
{
    /// <summary>Gets the level of the next round of a game.</summary>
    /// <param name="quizType">The game.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<QuizRecommendation> RecommendAsync(QuizType quizType, CancellationToken cancellationToken = default);

    /// <summary>Gets the running score of every cognitive dimension with recent scores, from 0 to 100.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyDictionary<CognitiveDimension, double>> GetDimensionScoresAsync(CancellationToken cancellationToken = default);

    /// <summary>Picks the next game at random, games of weaker dimensions more often.</summary>
    /// <param name="available">The games to choose from; at least one.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<QuizType> ChooseQuizTypeAsync(IReadOnlyList<QuizType> available, CancellationToken cancellationToken = default);
}
