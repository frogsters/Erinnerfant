using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The diary <see cref="IQuizQuestionSource"/> of the morning routine (issue #49): recall prompts about the highlights of
/// yesterday and the last week, ranked like the diary summary, mixing "Lückentext" with four chips, a "Ja/Nein" check of
/// a true or gently altered statement and "Gestern oder letzte Woche?". Sparse days are filled with easy catalog
/// questions from "Alltag" and "Biografie", so a round is always playable.
/// </summary>
public sealed class DiaryQuestionSource : IQuizQuestionSource
{
    /// <summary>The highlights taken per period (yesterday, the six days before).</summary>
    public const int HighlightsPerPeriod = 3;

    /// <summary>The days the diary source looks back, yesterday included.</summary>
    public const int LookBackDays = 7;

    /// <summary>The topics of the catalog questions filling sparse rounds.</summary>
    public static readonly IReadOnlyList<QuestionTopic> FallbackTopics = [QuestionTopic.EverydayLife, QuestionTopic.Biography];

    private static readonly QuizPromptKind[] MixedKinds = [QuizPromptKind.Cloze, QuizPromptKind.YesNo, QuizPromptKind.Temporal, QuizPromptKind.Cloze, QuizPromptKind.YesNo];
    private static readonly QuizPromptKind[] SinglePeriodKinds = [QuizPromptKind.Cloze, QuizPromptKind.YesNo];

    private readonly IDataPoolService _pool;
    private readonly IDiarySummaryBuilder _summaries;
    private readonly IQuestionCatalogService _catalog;
    private readonly ILogger<DiaryQuestionSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryQuestionSource"/> class.
    /// </summary>
    public DiaryQuestionSource(IDataPoolService pool, IDiarySummaryBuilder summaries, IQuestionCatalogService catalog, ILogger<DiaryQuestionSource> logger)
    {
        _pool = pool;
        _summaries = summaries;
        _catalog = catalog;
        _logger = logger;
    }

    /// <inheritdoc />
    public QuizQuestionSourceKind Kind => QuizQuestionSourceKind.Diary;

    /// <inheritdoc />
    public async Task<IReadOnlyList<QuizPrompt>> GetPromptsAsync(QuizQuestionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Count <= 0)
        {
            return [];
        }

        var entries = await ReadEntriesAsync(request.Day, cancellationToken).ConfigureAwait(false);
        var prompts = BuildDiaryPrompts(request, entries).ToList();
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

    /// <summary>Builds the diary prompts of a round from the entries of the last days; at most one prompt per entry.</summary>
    /// <param name="request">The round.</param>
    /// <param name="entries">The data pool entries of the days before <see cref="QuizQuestionRequest.Day"/>.</param>
    public IReadOnlyList<QuizPrompt> BuildDiaryPrompts(QuizQuestionRequest request, IReadOnlyList<DataPoolEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(entries);
        var yesterday = request.Day.AddDays(-1);
        var first = request.Day.AddDays(-LookBackDays);
        var usable = entries
            .Where(e => e.Kind != DataPoolSourceKind.Contact && e.IsScorable && e.Day >= first && e.Day <= yesterday && !string.IsNullOrWhiteSpace(e.Title))
            .ToList();
        var recent = _summaries.SelectHighlights(usable.Where(e => e.Day == yesterday).ToList(), HighlightsPerPeriod);
        var week = _summaries.SelectHighlights(usable.Where(e => e.Day < yesterday).ToList(), HighlightsPerPeriod);
        var ordered = Interleave(recent, week).ToList();
        var kinds = recent.Count > 0 && week.Count > 0 ? MixedKinds : SinglePeriodKinds;
        var random = new DeterministicRandom(request.Seed);

        var prompts = new List<QuizPrompt>();
        for (var i = 0; i < ordered.Count && prompts.Count < request.Count; i++)
        {
            var entry = ordered[i];
            var kind = kinds[prompts.Count % kinds.Length];
            prompts.Add(kind switch
            {
                QuizPromptKind.Temporal => Temporal(entry, yesterday),
                QuizPromptKind.YesNo => YesNo(entry, request.Day, usable, random),
                _ => Cloze(entry, request.Day, usable, random)
            });
        }

        return prompts;
    }

    private async Task<IReadOnlyList<DataPoolEntry>> ReadEntriesAsync(DateOnly day, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _pool.GetEntriesAsync(new DataPoolRange(day.AddDays(-LookBackDays), day.AddDays(-1)), cancellationToken: cancellationToken).ConfigureAwait(false);
            return result.Entries;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Without readable diary data the round consists of catalog questions.
            _logger.LogError(ex, "Reading the diary for the recall quiz failed");
            return [];
        }
    }

    private static IEnumerable<DataPoolEntry> Interleave(IReadOnlyList<DataPoolEntry> first, IReadOnlyList<DataPoolEntry> second)
    {
        for (var i = 0; i < Math.Max(first.Count, second.Count); i++)
        {
            if (i < first.Count)
            {
                yield return first[i];
            }

            if (i < second.Count)
            {
                yield return second[i];
            }
        }
    }

    private static QuizPrompt Cloze(DataPoolEntry entry, DateOnly today, IReadOnlyList<DataPoolEntry> usable, DeterministicRandom random)
    {
        var title = DiarySummaryBuilder.Shorten(entry.Title);
        var options = new List<string> { title };
        options.AddRange(Distractors(entry, title, usable).Take(3));
        CatalogQuestionSource.Shuffle(options, random);
        return new QuizPrompt(
            $"diary:cloze:{entry.SourceEntityId:N}",
            QuizPromptKind.Cloze,
            AppResources.DiaryQuizClozeInstruction,
            Statement(entry, today, AppResources.DiaryQuizBlank),
            options,
            options.IndexOf(title));
    }

    private static QuizPrompt YesNo(DataPoolEntry entry, DateOnly today, IReadOnlyList<DataPoolEntry> usable, DeterministicRandom random)
    {
        var title = DiarySummaryBuilder.Shorten(entry.Title);
        var isTrue = random.Next(2) == 0;
        var shown = isTrue ? title : Distractors(entry, title, usable).First();
        return new QuizPrompt(
            $"diary:yesno:{entry.SourceEntityId:N}",
            QuizPromptKind.YesNo,
            AppResources.DiaryQuizYesNoInstruction,
            Statement(entry, today, shown),
            [AppResources.QuizOptionYes, AppResources.QuizOptionNo],
            isTrue ? 0 : 1);
    }

    private static QuizPrompt Temporal(DataPoolEntry entry, DateOnly yesterday) => new(
        $"diary:when:{entry.SourceEntityId:N}",
        QuizPromptKind.Temporal,
        AppResources.DiaryQuizTemporalInstruction,
        string.Format(CultureInfo.CurrentCulture, AppResources.DiaryQuizTemporalTextFormat, KindName(entry), DiarySummaryBuilder.Shorten(entry.Title)),
        [AppResources.QuizOptionYesterday, AppResources.QuizOptionLastWeek],
        entry.Day == yesterday ? 0 : 1);

    /// <summary>
    /// Gets plausible wrong answers: titles of other entries of the same type first, then of other types, finally the
    /// fixed names or everyday activities of the resources; distinct and never the right title.
    /// </summary>
    private static IEnumerable<string> Distractors(DataPoolEntry entry, string title, IReadOnlyList<DataPoolEntry> usable)
    {
        var category = DiarySummaryBuilder.GetCategory(entry);
        var fallback = (entry.Kind == DataPoolSourceKind.Call ? AppResources.DiaryQuizFallbackNames : AppResources.DiaryQuizFallbackActivities)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var candidates = usable.Where(e => DiarySummaryBuilder.GetCategory(e) == category)
            .Concat(entry.Kind == DataPoolSourceKind.Call ? [] : usable.Where(e => e.Kind != DataPoolSourceKind.Call))
            .OrderBy(e => e.LocalTime)
            .Select(e => DiarySummaryBuilder.Shorten(e.Title))
            .Concat(fallback);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { title };
        foreach (var candidate in candidates)
        {
            if (seen.Add(candidate))
            {
                yield return candidate;
            }
        }
    }

    private static string Statement(DataPoolEntry entry, DateOnly today, string title)
    {
        var template = DiarySummaryBuilder.GetCategory(entry) switch
        {
            DiarySummaryBuilder.SummaryCategory.Appointment => AppResources.DiaryQuizStatementAppointmentFormat,
            DiarySummaryBuilder.SummaryCategory.Call => entry.CallDirection == CallDirection.Missed
                ? AppResources.DiaryQuizStatementCallMissedFormat
                : AppResources.DiaryQuizStatementCallFormat,
            DiarySummaryBuilder.SummaryCategory.Visit => AppResources.DiaryQuizStatementVisitFormat,
            DiarySummaryBuilder.SummaryCategory.Trip => AppResources.DiaryQuizStatementTripFormat,
            _ => AppResources.DiaryQuizStatementEventFormat
        };
        return string.Format(CultureInfo.CurrentCulture, template, DayPhrase(entry, today), title);
    }

    /// <summary>Gets "Gestern um 10:00 Uhr" or "Vor 3 Tagen".</summary>
    private static string DayPhrase(DataPoolEntry entry, DateOnly today)
    {
        var days = today.DayNumber - entry.Day.DayNumber;
        var day = days == 1
            ? AppResources.QuizOptionYesterday
            : string.Format(CultureInfo.CurrentCulture, AppResources.DiaryQuizDaysAgoFormat, days);
        return entry.HasTimeOfDay
            ? string.Format(CultureInfo.CurrentCulture, AppResources.DiaryQuizDayAtFormat, day, entry.LocalTime)
            : day;
    }

    private static string KindName(DataPoolEntry entry) => DiarySummaryBuilder.GetCategory(entry) switch
    {
        DiarySummaryBuilder.SummaryCategory.Appointment => AppResources.DiaryQuizKindAppointment,
        DiarySummaryBuilder.SummaryCategory.Call => AppResources.DiaryQuizKindCall,
        DiarySummaryBuilder.SummaryCategory.Visit => AppResources.DiaryQuizKindVisit,
        DiarySummaryBuilder.SummaryCategory.Trip => AppResources.DiaryQuizKindTrip,
        _ => AppResources.DiaryQuizKindEvent
    };
}
