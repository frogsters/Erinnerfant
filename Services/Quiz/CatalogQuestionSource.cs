using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The standard <see cref="IQuizQuestionSource"/> (issue #49): multiple-choice prompts from the question catalog
/// (issue #44), by default from "Alltag", "Biografie" and "Allgemeinwissen".
/// </summary>
public sealed class CatalogQuestionSource : IQuizQuestionSource
{
    /// <summary>The topics asked when the request names none.</summary>
    public static readonly IReadOnlyList<QuestionTopic> DefaultTopics =
        [QuestionTopic.EverydayLife, QuestionTopic.Biography, QuestionTopic.GeneralKnowledge];

    private readonly IQuestionCatalogService _catalog;
    private readonly ILogger<CatalogQuestionSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogQuestionSource"/> class.
    /// </summary>
    public CatalogQuestionSource(IQuestionCatalogService catalog, ILogger<CatalogQuestionSource> logger)
    {
        _catalog = catalog;
        _logger = logger;
    }

    /// <inheritdoc />
    public QuizQuestionSourceKind Kind => QuizQuestionSourceKind.Catalog;

    /// <inheritdoc />
    public async Task<IReadOnlyList<QuizPrompt>> GetPromptsAsync(QuizQuestionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Count <= 0)
        {
            return [];
        }

        var questions = new List<CatalogQuestion>();
        try
        {
            foreach (var topic in request.Topics ?? DefaultTopics)
            {
                questions.AddRange(await _catalog.GetQuestionsAsync(topic, request.Difficulty, cancellationToken: cancellationToken).ConfigureAwait(false));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A missing catalog leaves the round shorter; the game shows a calm message instead of failing.
            _logger.LogError(ex, "Reading the question catalog for a quiz round failed");
        }

        return BuildPrompts(questions, request.Count, request.Seed);
    }

    /// <summary>Picks <paramref name="count"/> questions deterministically and shuffles their four answers.</summary>
    /// <param name="questions">The candidate questions.</param>
    /// <param name="count">The wanted number of prompts.</param>
    /// <param name="seed">The seed of the choice.</param>
    public static IReadOnlyList<QuizPrompt> BuildPrompts(IEnumerable<CatalogQuestion> questions, int count, int seed)
    {
        ArgumentNullException.ThrowIfNull(questions);
        var pool = questions
            .Where(q => q.WrongAnswers.Count >= 3)
            .DistinctBy(q => q.Id, StringComparer.Ordinal)
            .OrderBy(q => q.Id, StringComparer.Ordinal)
            .ToList();
        var random = new DeterministicRandom(seed);
        Shuffle(pool, random);

        var prompts = new List<QuizPrompt>();
        foreach (var question in pool)
        {
            if (prompts.Count >= count)
            {
                break;
            }

            var answers = new List<string> { question.CorrectAnswer };
            answers.AddRange(question.WrongAnswers.Take(3));
            if (answers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != answers.Count)
            {
                continue;
            }

            Shuffle(answers, random);
            prompts.Add(new QuizPrompt(
                question.Id,
                QuizPromptKind.MultipleChoice,
                AppResources.RecallQuizChoiceInstruction,
                question.Question,
                answers,
                answers.IndexOf(question.CorrectAnswer)));
        }

        return prompts;
    }

    /// <summary>Shuffles <paramref name="items"/> in place (Fisher–Yates).</summary>
    internal static void Shuffle<T>(IList<T> items, DeterministicRandom random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
