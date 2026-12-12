using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// A source of quiz prompts (issue #49): a game asks it for a round instead of generating questions itself, so the same
/// game can play catalog questions or the day's diary recall, chosen at launch time.
/// </summary>
public interface IQuizQuestionSource
{
    /// <summary>Gets the kind of the source, see <see cref="IQuizQuestionSourceResolver"/>.</summary>
    QuizQuestionSourceKind Kind { get; }

    /// <summary>Builds the prompts of a round; deterministic for the same request and never throwing for missing data.</summary>
    /// <param name="request">The round.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Up to <see cref="QuizQuestionRequest.Count"/> prompts with distinct ids; empty only without any data.</returns>
    Task<IReadOnlyList<QuizPrompt>> GetPromptsAsync(QuizQuestionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Picks the <see cref="IQuizQuestionSource"/> of a launch (issue #49).</summary>
public interface IQuizQuestionSourceResolver
{
    /// <summary>Gets the source of <paramref name="kind"/>; an unknown kind falls back to the catalog.</summary>
    IQuizQuestionSource Resolve(QuizQuestionSourceKind kind);
}
