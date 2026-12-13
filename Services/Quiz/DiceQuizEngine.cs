using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="IDiceQuizEngine"/>.</summary>
public sealed class DiceQuizEngine : IDiceQuizEngine
{
    private const int InsightRounds = 100;

    private readonly IMatchingService _matching;
    private readonly IProfileAnswerRepository _profileAnswers;
    private readonly IDiceQuizRoundRepository _rounds;
    private readonly IRandomProvider _random;
    private readonly TimeProvider _time;
    private readonly ILogger<DiceQuizEngine> _logger;
    private readonly IPlayerAgeProvider? _ages;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizEngine"/> class.
    /// </summary>
    public DiceQuizEngine(
        IMatchingService matching,
        IProfileAnswerRepository profileAnswers,
        IDiceQuizRoundRepository rounds,
        IRandomProvider random,
        TimeProvider time,
        ILogger<DiceQuizEngine> logger,
        IPlayerAgeProvider? ages = null)
    {
        _ages = ages;
        _matching = matching;
        _profileAnswers = profileAnswers;
        _rounds = rounds;
        _random = random;
        _time = time;
        _logger = logger;
    }

    /// <summary>Gets how many of the intermediate questions may build the profile: 1 of 3 or 5, 2 of 7 or 8.</summary>
    public static int ProfileQuestionSlots(int distractors) => (distractors + 1) / 4;

    /// <inheritdoc />
    public async Task<DiceQuizRound> CreateRoundAsync(int level, PlayerKind player, CancellationToken cancellationToken = default)
    {
        var parameters = DiceQuizLevelCatalog.Get(level);
        var seed = (int)(_random.NextDouble() * int.MaxValue);
        var profile = player == PlayerKind.MainUser
            ? await GetDueProfileQuestionsAsync(ProfileQuestionSlots(parameters.DistractorCount)).ConfigureAwait(false)
            : [];

        var random = new DeterministicRandom(seed ^ 0x5EED);
        var remaining = EverydayQuestionCatalog.All.ToList();
        var questions = new List<DiceQuizQuestion>();
        for (var i = 0; i < parameters.DistractorCount - profile.Count; i++)
        {
            var index = random.Next(remaining.Count);
            questions.Add(DiceQuizQuestion.FromId(remaining[index].Id));
            remaining.RemoveAt(index);
        }

        // Profile questions come second and second to last, so the round starts and ends lightly.
        var positions = new[] { 1, questions.Count - 1 };
        for (var i = 0; i < profile.Count; i++)
        {
            questions.Insert(Math.Min(positions[i] + i, questions.Count), DiceQuizQuestion.FromId(profile[i].Id));
        }

        return new DiceQuizRound(parameters, DiceQuizLevelCatalog.ModeFor(level), seed, questions);
    }

    /// <inheritdoc />
    public DiceQuizRound Restore(GameSession session) => DiceQuizRound.Restore(session);

    /// <inheritdoc />
    public async Task<DiceQuizAnswerFeedback> AnswerQuestionAsync(DiceQuizRound round, string? input, PlayerKind player, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(round);
        var question = round.CurrentQuestion ?? throw new InvalidOperationException("No intermediate question is open.");
        var feedback = string.IsNullOrWhiteSpace(input)
            ? new DiceQuizAnswerFeedback(DiceQuizFeedback.Skipped)
            : question.Profile is { } profile
                ? await AnswerProfileAsync(round, profile, input, player).ConfigureAwait(false)
                : await AnswerEverydayAsync(question.Everyday!, input, cancellationToken).ConfigureAwait(false);

        round.QuestionIndex++;
        if (round.QuestionIndex >= round.Questions.Count)
        {
            round.Phase = DiceQuizPhase.Recalling;
        }

        return feedback;
    }

    /// <inheritdoc />
    public Task<ListMatchResult> EvaluateRecallAsync(DiceQuizRound round, string? input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(round);
        var expected = round.Items.Select(i => i.ToAnswerKey()).ToList();
        var others = DiceQuizItemPool.For(round.Mode).Where(i => !round.Items.Contains(i)).Select(i => i.ToAnswerKey()).ToList();
        var order = round.Mode == DiceQuizMode.Numbers ? ItemOrder.Ordered : ItemOrder.Any;
        return _matching.MatchItemsAsync(input, expected, others, order, cancellationToken);
    }

    /// <inheritdoc />
    public IReadOnlyList<DiceQuizItem> ResolveNamedItems(DiceQuizRound round, string? input)
    {
        ArgumentNullException.ThrowIfNull(round);
        if (string.IsNullOrWhiteSpace(input))
        {
            return [];
        }

        return DiceQuizItemPool.For(round.Mode)
            .Where(item => _matching.EvaluateItems(input, [item.ToAnswerKey()], [], ItemOrder.Any).Hits > 0)
            .ToList();
    }

    /// <inheritdoc />
    public async Task CompleteRoundAsync(DiceQuizRound round, PlayerKind player, ListMatchResult recall, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(recall);
        if (player != PlayerKind.MainUser)
        {
            return;
        }

        await _rounds.AddAsync(new DiceQuizRoundRecord
        {
            Id = Guid.NewGuid(),
            RecordedAtUtc = _time.GetUtcNow().UtcDateTime,
            DifficultyLevel = round.Level.Level,
            Mode = round.Mode,
            ItemCount = round.Items.Count,
            DistractorCount = round.Questions.Count,
            RecallAccuracy = recall.Accuracy,
            ProfileAnswersCompared = round.ProfileCompared,
            ProfileAnswersConsistent = round.ProfileConsistent,
            PlayerAgeYears = await _ages.TryGetPrimaryUserAgeAsync(_logger).ConfigureAwait(false)
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<DiceQuizInsights> GetInsightsAsync(CancellationToken cancellationToken = default)
    {
        var (compared, consistent) = await _profileAnswers.GetStabilityCountsAsync().ConfigureAwait(false);
        var rounds = await _rounds.GetRecentAsync(InsightRounds).ConfigureAwait(false);
        return new DiceQuizInsights(
            compared == 0 ? null : Math.Round((double)consistent / compared, 3),
            DiceQuizInsights.CalculateDistractionResistance(rounds.Select(r => (r.DistractorCount, r.RecallAccuracy))));
    }

    private async Task<IReadOnlyList<ProfileQuestion>> GetDueProfileQuestionsAsync(int count)
    {
        if (count <= 0)
        {
            return [];
        }

        var last = await _profileAnswers.GetLastAnsweredAsync().ConfigureAwait(false);
        var now = _time.GetUtcNow().UtcDateTime;
        return ProfileQuestionCatalog.All
            .Select(q => (Question: q, Last: last.TryGetValue(q.Id, out var at) ? at : (DateTime?)null))
            .Where(x => x.Last is null || x.Last.Value.AddDays(x.Question.RepetitionIntervalDays) <= now)
            .OrderBy(x => x.Last ?? DateTime.MinValue)
            .Take(count)
            .Select(x => x.Question)
            .ToList();
    }

    private async Task<DiceQuizAnswerFeedback> AnswerEverydayAsync(EverydayQuestion question, string input, CancellationToken cancellationToken)
    {
        // Everyday answers are never logged or scored; they only get a friendly word.
        var key = question.IsYesNo
            ? AnswerKey.YesNo(question.CorrectIndex != 1, question.Text)
            : question.CorrectIndex is { } correct
                ? new AnswerKey([question.Options[correct]], question.Options.Where((_, i) => i != correct).ToList(), Question: question.Text)
                : new AnswerKey(question.Options, Question: question.Text);
        var result = await _matching.MatchAsync(input, key, cancellationToken).ConfigureAwait(false);
        if (result.Outcome == MatchOutcome.Unknown)
        {
            return new DiceQuizAnswerFeedback(DiceQuizFeedback.NotRecognized);
        }

        if (question.CorrectIndex is not { } right)
        {
            return new DiceQuizAnswerFeedback(DiceQuizFeedback.Thanks);
        }

        return result.IsMatch
            ? new DiceQuizAnswerFeedback(DiceQuizFeedback.Right)
            : new DiceQuizAnswerFeedback(DiceQuizFeedback.Wrong, question.Options[right]);
    }

    private async Task<DiceQuizAnswerFeedback> AnswerProfileAsync(DiceQuizRound round, ProfileQuestion question, string input, PlayerKind player)
    {
        if (player != PlayerKind.MainUser)
        {
            // Guests never get profile questions; a stale one is answered without keeping anything.
            return new DiceQuizAnswerFeedback(DiceQuizFeedback.Thanks);
        }

        try
        {
            var previous = await _profileAnswers.GetLatestAsync(question.Id).ConfigureAwait(false);
            bool? consistent = previous is null ? null : Agrees(previous.Answer, input);
            await _profileAnswers.AddAsync(new ProfileAnswerRecord
            {
                Id = Guid.NewGuid(),
                QuestionId = question.Id,
                ProfileField = question.ProfileField,
                Answer = input.Trim(),
                AnsweredAtUtc = _time.GetUtcNow().UtcDateTime,
                IsConsistent = consistent
            }).ConfigureAwait(false);
            if (consistent is { } agrees)
            {
                round.ProfileCompared++;
                round.ProfileConsistent += agrees ? 1 : 0;
            }
        }
        catch (Exception ex)
        {
            // The profile is built silently; a storage failure must not interrupt the game.
            _logger.LogError(ex, "Keeping a profile answer failed");
        }

        return new DiceQuizAnswerFeedback(DiceQuizFeedback.Thanks);
    }

    private bool Agrees(string previous, string current)
    {
        var before = _matching.DetectPolarity(previous);
        if (before != AnswerPolarity.None && TextNormalizer.Tokenize(previous).Length <= 2)
        {
            return _matching.DetectPolarity(current) == before;
        }

        return _matching.Evaluate(current, AnswerKey.Of(previous)).IsMatch || _matching.Evaluate(previous, AnswerKey.Of(current)).IsMatch;
    }
}
