using Erinnerfant.Data;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// An <see cref="IQuizQuestionSource"/> backed by the local knowledge database (issue #139). Builds personal recall
/// prompts from active <see cref="KnowledgeEntry"/> records and fills sparse rounds with easy catalog questions.
/// </summary>
public sealed class KnowledgeQuestionSource : IQuizQuestionSource
{
    /// <summary>Catalog topics used when the knowledge database does not yet hold enough entries for a full round.</summary>
    public static readonly IReadOnlyList<QuestionTopic> FallbackTopics = [QuestionTopic.EverydayLife, QuestionTopic.Biography];

    private readonly IKnowledgeRepository _knowledge;
    private readonly IQuestionCatalogService _catalog;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<KnowledgeQuestionSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeQuestionSource"/> class.
    /// </summary>
    public KnowledgeQuestionSource(
        IKnowledgeRepository knowledge,
        IQuestionCatalogService catalog,
        TimeProvider timeProvider,
        ILogger<KnowledgeQuestionSource> logger)
    {
        _knowledge = knowledge;
        _catalog = catalog;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public QuizQuestionSourceKind Kind => QuizQuestionSourceKind.Knowledge;

    /// <inheritdoc />
    public async Task<IReadOnlyList<QuizPrompt>> GetPromptsAsync(QuizQuestionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Count <= 0)
        {
            return [];
        }

        var entries = await ReadActiveEntriesAsync(cancellationToken).ConfigureAwait(false);
        var prompts = BuildPrompts(request, entries).ToList();
        if (prompts.Count < request.Count)
        {
            var fallback = new CatalogQuestionSource(_catalog, NullLogger<CatalogQuestionSource>.Instance);
            var filler = await fallback.GetPromptsAsync(
                new QuizQuestionRequest(request.Day, request.Count - prompts.Count, request.Variant, FallbackTopics, QuestionDifficulty.Easy),
                cancellationToken).ConfigureAwait(false);
            prompts.AddRange(filler.Where(f => prompts.All(p => p.Id != f.Id)));
        }

        return prompts;
    }

    /// <summary>Builds deterministic prompts from active knowledge entries.</summary>
    public static IReadOnlyList<QuizPrompt> BuildPrompts(QuizQuestionRequest request, IReadOnlyList<KnowledgeEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(entries);
        if (request.Count <= 0 || entries.Count == 0)
        {
            return [];
        }

        var random = new DeterministicRandom(request.Seed);
        var candidates = entries
            .Where(e => !string.IsNullOrWhiteSpace(e.Content))
            .OrderBy(e => e.Id)
            .ToList();
        Shuffle(candidates, random);

        var prompts = new List<QuizPrompt>();
        foreach (var entry in candidates)
        {
            if (prompts.Count >= request.Count)
            {
                break;
            }

            var prompt = TryBuildPrompt(entry, candidates, random);
            if (prompt is not null && prompts.All(p => p.Id != prompt.Id))
            {
                prompts.Add(prompt);
            }
        }

        return prompts;
    }

    private static QuizPrompt? TryBuildPrompt(KnowledgeEntry entry, IReadOnlyList<KnowledgeEntry> pool, DeterministicRandom random)
    {
        var context = KnowledgeContext.FromJson(entry.ContextJson);

        if (entry.Type == KnowledgeEntryType.Person && !string.IsNullOrWhiteSpace(context.PersonName) && !string.IsNullOrWhiteSpace(context.Relationship))
        {
            var distractors = pool
                .Where(e => e.Id != entry.Id && e.Type == KnowledgeEntryType.Person)
                .Select(e => KnowledgeContext.FromJson(e.ContextJson).Relationship)
                .Where(r => !string.IsNullOrWhiteSpace(r) && !string.Equals(r, context.Relationship, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3)
                .ToList();

            if (distractors.Count >= 1)
            {
                var options = new List<string> { context.Relationship! };
                options.AddRange(distractors!);
                Shuffle(options, random);
                var correctIndex = options.IndexOf(context.Relationship!);
                return new QuizPrompt(
                    $"knowledge:{entry.Id:N}",
                    QuizPromptKind.MultipleChoice,
                    AppResources.RecallQuizChoiceInstruction,
                    $"Wer ist {context.PersonName} für dich?",
                    options,
                    correctIndex);
            }
        }

        if (entry.Type == KnowledgeEntryType.ProfileFact && !string.IsNullOrWhiteSpace(context.QuestionText))
        {
            var distractors = pool
                .Where(e => e.Id != entry.Id && e.Type == KnowledgeEntryType.ProfileFact && !string.Equals(e.Content, entry.Content, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Content.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3)
                .ToList();

            if (distractors.Count >= 1)
            {
                var options = new List<string> { entry.Content.Trim() };
                options.AddRange(distractors);
                Shuffle(options, random);
                var correctIndex = options.IndexOf(entry.Content.Trim());
                return new QuizPrompt(
                    $"knowledge:{entry.Id:N}",
                    QuizPromptKind.MultipleChoice,
                    AppResources.RecallQuizChoiceInstruction,
                    context.QuestionText!,
                    options,
                    correctIndex);
            }
        }

        return new QuizPrompt(
            $"knowledge:{entry.Id:N}",
            QuizPromptKind.YesNo,
            AppResources.DiaryQuizYesNoInstruction,
            $"Stimmt das? {entry.Content}",
            [AppResources.QuizOptionYes, AppResources.QuizOptionNo],
            0);
    }

    private async Task<IReadOnlyList<KnowledgeEntry>> ReadActiveEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            return await _knowledge.QueryAsync(new KnowledgeQuery(ActiveAtUtc: now), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading active knowledge entries for a quiz round failed");
            return [];
        }
    }

    private static void Shuffle<T>(IList<T> items, DeterministicRandom random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
