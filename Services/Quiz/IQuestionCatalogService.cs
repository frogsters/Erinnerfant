using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>Loads the 1,000-question catalog (issue #44) once and filters it for the quizzes.</summary>
public interface IQuestionCatalogService
{
    /// <summary>Gets the whole catalog; an unreadable asset yields <see cref="QuestionCatalog.Empty"/>.</summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<QuestionCatalog> GetCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the questions matching every given filter; <c>null</c> filters match all.</summary>
    /// <param name="topic">The topic, or <c>null</c>.</param>
    /// <param name="difficulty">The difficulty, or <c>null</c>.</param>
    /// <param name="source">The source, or <c>null</c>.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<IReadOnlyList<CatalogQuestion>> GetQuestionsAsync(
        QuestionTopic? topic = null,
        QuestionDifficulty? difficulty = null,
        QuestionSource? source = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a question by its identifier, or <c>null</c>.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<CatalogQuestion?> FindAsync(string id, CancellationToken cancellationToken = default);
}
