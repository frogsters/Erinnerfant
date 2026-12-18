using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the shared question sources and the morning routine of issue #49.</summary>
public sealed class Issue49Tests : IAsyncDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 12);
    private static readonly DateOnly Yesterday = Today.AddDays(-1);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeDataPoolService _pool = new();
    private readonly FakeCatalog _catalog = new();
    private readonly InMemoryMorningState _state = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();
    private readonly CardService _cards;

    public Issue49Tests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task CatalogSource_IsDeterministicWithFourDistinctOptions()
    {
        var source = new CatalogQuestionSource(_catalog, NullLogger<CatalogQuestionSource>.Instance);
        var request = new QuizQuestionRequest(Today, 5);

        var first = await source.GetPromptsAsync(request);
        var second = await source.GetPromptsAsync(request);
        var other = await source.GetPromptsAsync(request with { Variant = 1 });

        Assert.Equal(5, first.Count);
        Assert.Equal(first.Select(p => p.Id), second.Select(p => p.Id));
        Assert.NotEqual(first.Select(p => p.Id), other.Select(p => p.Id));
        Assert.Equal(first.Count, first.Select(p => p.Id).Distinct().Count());
        Assert.All(first, p =>
        {
            Assert.Equal(QuizPromptKind.MultipleChoice, p.Kind);
            Assert.Equal(4, p.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.StartsWith("Richtig", p.CorrectOption, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task DiarySource_MixesClozeYesNoAndTemporalFromBothPeriods()
    {
        AddWeek();
        var prompts = await CreateDiarySource().GetPromptsAsync(new QuizQuestionRequest(Today, 5));

        Assert.Equal(5, prompts.Count);
        Assert.Equal(
            [QuizPromptKind.Cloze, QuizPromptKind.YesNo, QuizPromptKind.Temporal, QuizPromptKind.Cloze, QuizPromptKind.YesNo],
            prompts.Select(p => p.Kind));
        Assert.Equal(prompts.Count, prompts.Select(p => p.Id).Distinct().Count());

        var cloze = prompts[0];
        Assert.Contains("___", cloze.Text, StringComparison.Ordinal);
        Assert.Equal(4, cloze.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("Arzt Dr. Huber", cloze.CorrectOption);
        Assert.StartsWith("Gestern um 10:00 Uhr", cloze.Text, StringComparison.Ordinal);

        Assert.Equal(["Ja", "Nein"], prompts[1].Options);
        Assert.Equal(["Gestern", "Letzte Woche"], prompts[2].Options);
        Assert.All(prompts, p => Assert.InRange(p.CorrectIndex, 0, p.Options.Count - 1));
    }

    [Fact]
    public async Task DiarySource_IsDeterministicPerDayAndVariant()
    {
        AddWeek();
        var source = CreateDiarySource();

        var first = await source.GetPromptsAsync(new QuizQuestionRequest(Today, 5));
        var second = await source.GetPromptsAsync(new QuizQuestionRequest(Today, 5));

        Assert.Equal(first.Select(p => (p.Id, p.Text, string.Join("|", p.Options), p.CorrectIndex)), second.Select(p => (p.Id, p.Text, string.Join("|", p.Options), p.CorrectIndex)));
    }

    [Fact]
    public async Task DiarySource_OnlyYesterday_SkipsTemporalAndFillsFromTheEasyCatalog()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Yesterday, "Anna", 15));
        var prompts = await CreateDiarySource().GetPromptsAsync(new QuizQuestionRequest(Today, 5));

        Assert.Equal(5, prompts.Count);
        Assert.Equal(QuizPromptKind.Cloze, prompts[0].Kind);
        Assert.Contains("Anna", prompts[0].Options);
        Assert.Equal(4, prompts[0].Options.Count);
        Assert.DoesNotContain(prompts, p => p.Kind == QuizPromptKind.Temporal);
        Assert.Equal(4, prompts.Count(p => p.Kind == QuizPromptKind.MultipleChoice));
        Assert.All(_catalog.Requests, r => Assert.Equal(QuestionDifficulty.Easy, r.Difficulty));
        Assert.Equal([QuestionTopic.EverydayLife, QuestionTopic.Biography], _catalog.Requests.Select(r => r.Topic!.Value).Distinct());
    }

    [Fact]
    public async Task DiarySource_EmptyOrFailingDiary_StillGivesAPlayableRound()
    {
        _pool.Failure = new InvalidOperationException("broken");
        var prompts = await CreateDiarySource().GetPromptsAsync(new QuizQuestionRequest(Today, 5));

        Assert.Equal(5, prompts.Count);
        Assert.All(prompts, p => Assert.Equal(QuizPromptKind.MultipleChoice, p.Kind));
    }

    [Fact]
    public async Task DiarySource_IgnoresExcludedEntriesAndOlderDays()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Yesterday, "Geheim", 9) with { IsExcludedFromScoring = true });
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Today.AddDays(-9), "Alt", 9));
        var prompts = await CreateDiarySource().GetPromptsAsync(new QuizQuestionRequest(Today, 3));

        Assert.All(prompts, p => Assert.Equal(QuizPromptKind.MultipleChoice, p.Kind));
    }

    [Fact]
    public void Resolver_PicksTheSourceAndFallsBackToTheCatalog()
    {
        var catalog = new CatalogQuestionSource(_catalog, NullLogger<CatalogQuestionSource>.Instance);
        var diary = CreateDiarySource();

        Assert.Same(diary, new QuizQuestionSourceResolver([catalog, diary]).Resolve(QuizQuestionSourceKind.Diary));
        Assert.Same(catalog, new QuizQuestionSourceResolver([catalog]).Resolve(QuizQuestionSourceKind.Diary));
        Assert.Throws<ArgumentException>(() => new QuizQuestionSourceResolver([diary]));
    }

    [Fact]
    public void LaunchRequest_RoundTripsThroughNavigationParameters()
    {
        var launch = QuizLaunchRequest.ForMorningRoutine(Today);

        Assert.Equal(launch, QuizLaunchRequest.Parse(launch.ToParameters(), Today.AddDays(3)));
        Assert.Equal("diary", launch.ToParameters()[QuizLaunchRequest.SourceParameter]);
        Assert.Equal(new QuizLaunchRequest(QuizQuestionSourceKind.Diary, Yesterday), QuizLaunchRequest.Parse(new Dictionary<string, object> { ["source"] = "diary", ["day"] = "2026-12-11" }, Today));
        Assert.Equal(new QuizLaunchRequest(QuizQuestionSourceKind.Catalog, Today), QuizLaunchRequest.Parse(new Dictionary<string, object> { ["day"] = "kaputt" }, Today));
    }

    [Fact]
    public void DiaryRecall_IsScoredButNotInTheGamesMenu()
    {
        Assert.Equal(CognitiveDimension.LongTermMemory, QuizCatalog.Get(QuizType.DiaryRecall).Dimension);
        Assert.DoesNotContain(QuizCatalog.All, d => d.QuizType == QuizType.DiaryRecall);
        Assert.Equal(60, DiaryRecallScoring.Calculate([true, true, true, false, false]).ScoreValue);
    }

    [Fact]
    public void Settings_DefaultToAMorningRoutineAt0830AndRoundTrip()
    {
        var defaults = new AppSettings();
        var changed = defaults with { MorningRoutine = false, MorningRoutineMinutes = 450 };
        var stored = AppSettingsStorage.ToStoredValues(changed);

        Assert.True(defaults.MorningRoutine);
        Assert.Equal(new TimeOnly(8, 30), defaults.MorningRoutineTime);
        Assert.Equal(changed, AppSettingsStorage.FromStoredValues(k => stored.GetValueOrDefault(k), NullLogger.Instance));
        Assert.Equal(510, AppSettingsStorage.FromStoredValues(k => k == AppSettingsStorage.MorningRoutineMinutesKey ? "5000" : null, NullLogger.Instance).MorningRoutineMinutes);
    }

    [Theory]
    [InlineData(8, 29, false)]
    [InlineData(8, 30, true)]
    [InlineData(12, 29, true)]
    [InlineData(12, 30, false)]
    public void Producer_IsDueFromTheWakeUpTimeForFourHours(int hour, int minute, bool due) =>
        Assert.Equal(due, MorningRoutineCardProducer.IsDue(new TimeOnly(hour, minute), new TimeOnly(8, 30)));

    [Fact]
    public async Task Producer_OffersOneCardIntoTheMorningReviewUntilCompleted()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero));
        var producer = new MorningRoutineCardProducer(_state, time);
        var context = new ProactiveContext(time.GetUtcNow().UtcDateTime, Today, [], new AppSettings());

        var production = await producer.ProduceAsync(context);
        var card = Assert.Single(production.Candidates).Card;
        Assert.Equal(ProactiveCardType.MorningRoutine, card.CardType);
        Assert.Equal(ProactiveCardAction.Navigate, card.PrimaryAction);
        Assert.Equal("DiaryPage/MorningRoutinePage", card.PrimaryActionPayload);
        Assert.Equal(MorningRoutineService.CreateSourceKey(Today), card.SourceKey);

        Assert.Empty((await producer.ProduceAsync(context with { Settings = new AppSettings(MorningRoutine: false) })).Candidates);
        _state.LastCompletedDay = Today;
        Assert.Empty((await producer.ProduceAsync(context)).Candidates);
        Assert.Equal(ProactiveProducerPriority.MorningRoutine, producer.Priority);
    }

    [Fact]
    public async Task MorningRoutineViewModel_ShowsYesterdayAndTheWeekReadsAloudAndStartsTheDiaryQuiz()
    {
        AddWeek();
        var vm = new MorningRoutineViewModel(CreateRoutine(), _speech, _navigation, NullLogger<MorningRoutineViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.HasYesterdayEntries);
        Assert.True(vm.HasWeekEntries);
        Assert.False(vm.IsEmpty);
        Assert.Contains("Arzt", vm.YesterdaySummary, StringComparison.Ordinal);

        vm.ReadAloudCommand.Execute(null);
        Assert.Contains("Letzte Woche", Assert.Single(_speech.Spoken), StringComparison.Ordinal);

        await vm.StartQuizCommand.ExecuteAsync(null);
        var (route, parameters) = Assert.Single(_navigation.Pushed);
        Assert.Equal(Erinnerfant.Services.Routes.MemoryQuiz, route);
        Assert.Equal(QuizLaunchRequest.ForMorningRoutine(Today), QuizLaunchRequest.Parse(parameters!, Today));
    }

    [Fact]
    public async Task MorningRoutineViewModel_EmptyDiary_IsWarmAndNeverDeadEnds()
    {
        var vm = new MorningRoutineViewModel(CreateRoutine(), _speech, _navigation, NullLogger<MorningRoutineViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);
        await vm.LaterCommand.ExecuteAsync(null);

        Assert.True(vm.IsEmpty);
        Assert.False(vm.HasError);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task RecallQuiz_PlaysFiveDiaryPromptsScoresAndCompletesTheMorningRoutine()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        AddWeek();
        var routine = CreateRoutine();
        var vm = CreateQuiz(routine);
        vm.Initialize(QuizLaunchRequest.ForMorningRoutine(Today));

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsBriefing);
        Assert.Equal(vm.BriefingText, Assert.Single(_speech.Spoken));
        Assert.Equal(PlayerKind.MainUser, vm.PlayerBar.Player!.Kind);

        vm.StartCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(40));
        var answered = 0;
        while (!vm.IsFinished)
        {
            var prompt = vm.CurrentPrompt!;
            Assert.Equal($"Frage {answered + 1} von 5", vm.ProgressText);
            vm.ChooseCommand.Execute(vm.Options[answered == 0 ? (prompt.CorrectIndex + 1) % prompt.Options.Count : prompt.CorrectIndex]);
            Assert.True(vm.IsAnswered);
            Assert.True(vm.Options[prompt.CorrectIndex].IsRevealedCorrect);
            await vm.NextCommand.ExecuteAsync(null);
            answered++;
        }

        Assert.Equal(5, answered);
        Assert.Equal("4 von 5 richtig. Schön, wie viel du noch weißt!", vm.ResultText);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(QuizType.DiaryRecall, score.QuizType);
        Assert.Equal(80, score.ScoreValue);
        Assert.True(routine.IsCompleted(Today));

        await vm.DoneCommand.ExecuteAsync(null);
        Assert.Contains(Erinnerfant.Services.Routes.Main, _navigation.Visited);
    }

    [Fact]
    public async Task RecallQuiz_EndingEarlyRecordsAnAbortAndDoesNotComplete()
    {
        var routine = CreateRoutine();
        var vm = CreateQuiz(routine);
        vm.Initialize(QuizLaunchRequest.ForMorningRoutine(Today));
        await vm.LoadCommand.ExecuteAsync(null);
        vm.StartCommand.Execute(null);

        await vm.EndGameCommand.ExecuteAsync(null);

        Assert.False(routine.IsCompleted(Today));
        Assert.Equal(1, _navigation.BackCount);
    }

    private void AddWeek()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Appointment, Yesterday, "Arzt Dr. Huber", 10));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Yesterday, "Anna", 15));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Yesterday, "Kuchen gebacken", 17));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Appointment, Today.AddDays(-4), "Friseur", 9));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Today.AddDays(-3), "Spaziergang am See", 14));
    }

    private DiaryQuestionSource CreateDiarySource() =>
        new(_pool, new DiarySummaryBuilder(), _catalog, NullLogger<DiaryQuestionSource>.Instance);

    private MorningRoutineService CreateRoutine() =>
        new(_pool, new DiarySummaryBuilder(), _state, _cards, new ManualTimeProvider(new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero)), NullLogger<MorningRoutineService>.Instance);

    [Fact]
    public async Task RecallQuiz_Briefing_IsNotReadAloudByItself_WhenAutomaticReadingIsOff()
    {
        AddWeek();
        var vm = CreateQuiz(CreateRoutine());
        vm.Initialize(QuizLaunchRequest.ForMorningRoutine(Today));

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsBriefing);
        Assert.Empty(_speech.Spoken);

        vm.ReadAloudCommand.Execute(null);

        Assert.Equal([vm.BriefingText], _speech.Spoken);
    }

    [Fact]
    public async Task RecallQuiz_Briefing_IsReadAloudByItself_WhenAutomaticReadingIsOn()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        AddWeek();
        var vm = CreateQuiz(CreateRoutine());
        vm.Initialize(QuizLaunchRequest.ForMorningRoutine(Today));

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsBriefing);
        Assert.Equal([vm.BriefingText], _speech.Spoken);
    }

    private RecallQuizViewModel CreateQuiz(MorningRoutineService routine)
    {
        var resolver = new QuizQuestionSourceResolver([new CatalogQuestionSource(_catalog, NullLogger<CatalogQuestionSource>.Instance), CreateDiarySource()]);
        return new RecallQuizViewModel(
            resolver,
            new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance),
            new PlayerService(_db.People, NullLogger<PlayerService>.Instance),
            routine,
            _speech,
            _settings,
            new QuizInvitationService(_cards, _db.Scores, new FakeFeatureFlagService(), _time),
            _navigation,
            new FakeDialogService(),
            _time,
            NullLogger<RecallQuizViewModel>.Instance);
    }

    private sealed class InMemoryMorningState : IMorningRoutineStateStore
    {
        public DateOnly? LastCompletedDay { get; set; }
    }

    private sealed class FakeCatalog : IQuestionCatalogService
    {
        private readonly List<CatalogQuestion> _questions = Enumerable.Range(1, 30)
            .Select(i => new CatalogQuestion(
                $"AL-{i:0000}",
                (QuestionTopic)(i % 4),
                (QuestionDifficulty)(i % 3),
                $"Frage {i}?",
                $"Richtig {i}",
                [$"Falsch A{i}", $"Falsch B{i}", $"Falsch C{i}"],
                QuestionSource.Curated,
                "CC0-1.0",
                "test"))
            .ToList();

        public List<(QuestionTopic? Topic, QuestionDifficulty? Difficulty)> Requests { get; } = [];

        public Task<QuestionCatalog> GetCatalogAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<CatalogQuestion>> GetQuestionsAsync(QuestionTopic? topic = null, QuestionDifficulty? difficulty = null, QuestionSource? source = null, CancellationToken cancellationToken = default)
        {
            Requests.Add((topic, difficulty));
            return Task.FromResult<IReadOnlyList<CatalogQuestion>>(_questions.Where(q => (topic is null || q.Topic == topic) && (difficulty is null || q.Difficulty == difficulty)).ToList());
        }

        public Task<CatalogQuestion?> FindAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_questions.FirstOrDefault(q => q.Id == id));
    }
}
