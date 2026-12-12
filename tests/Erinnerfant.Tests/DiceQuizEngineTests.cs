using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the levels, catalogs, rounds, engine and silent measures of the "Durchgerüttelt" (issue #35).</summary>
public sealed class DiceQuizEngineTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly DiceQuizEngine _engine;

    public DiceQuizEngineTests()
    {
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);
        _engine = new DiceQuizEngine(matching, _db.ProfileAnswers, _db.DiceQuizRounds, new FixedRandomProvider(0.42), _time, NullLogger<DiceQuizEngine>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public void ResolveNamedItems_FindsEveryAnimalTheAnswerNamesIncludingAliases()
    {
        var named = _engine.ResolveNamedItems(SoundRound(), "Hund, Miau und die Kuh");

        Assert.Equal(["cat", "cow", "dog"], named.Select(i => i.Key).Order(StringComparer.Ordinal));
        Assert.All(named, i => Assert.Contains(i, DiceQuizItemPool.For(DiceQuizMode.AnimalSounds)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bla bla")]
    public void ResolveNamedItems_ReturnsNothingForEmptyOrUnknownAnswers(string? input) =>
        Assert.Empty(_engine.ResolveNamedItems(SoundRound(), input));

    [Fact]
    public void ResolveNamedItems_IgnoresNegatedAnimals()
    {
        var named = _engine.ResolveNamedItems(SoundRound(), "nicht der Hund sondern die Katze");

        Assert.Equal(["cat"], named.Select(i => i.Key));
    }

    private static DiceQuizRound SoundRound() => new(DiceQuizLevelCatalog.Get(6), DiceQuizMode.AnimalSounds, 1, []);

    [Fact]
    public void Levels_AreTwentyDeterministicStepsFromOneToFourItemsAndThreeToEightQuestions()
    {
        var levels = DiceQuizLevelCatalog.Levels;

        Assert.Equal(20, levels.Count);
        Assert.Equal(Enumerable.Range(1, 20), levels.Select(l => l.Level));
        Assert.Equal((1, 3), (levels[0].ItemCount, levels[0].DistractorCount));
        Assert.Equal((4, 8), (levels[^1].ItemCount, levels[^1].DistractorCount));
        Assert.Equal([1, 2, 3, 4], levels.Select(l => l.ItemCount).Distinct());
        Assert.Equal([3, 5, 7, 8], levels.Select(l => l.DistractorCount).Distinct().Order());
        Assert.All(levels.Zip(levels.Skip(1)), pair =>
        {
            Assert.True(pair.Second.ItemCount >= pair.First.ItemCount);
            Assert.True(pair.Second.ItemCount > pair.First.ItemCount || pair.Second.DistractorCount > pair.First.DistractorCount || pair.Second.ViewingTime < pair.First.ViewingTime);
        });
        Assert.Equal(QuizType.DiceQuiz, QuizCatalog.Get(QuizType.DiceQuiz).QuizType);
    }

    [Theory]
    [InlineData(1, DiceQuizMode.Dice)]
    [InlineData(2, DiceQuizMode.Symbols)]
    [InlineData(3, DiceQuizMode.Colors)]
    [InlineData(4, DiceQuizMode.Numbers)]
    [InlineData(5, DiceQuizMode.Words)]
    [InlineData(6, DiceQuizMode.AnimalSounds)]
    [InlineData(7, DiceQuizMode.Dice)]
    [InlineData(8, DiceQuizMode.Symbols)]
    [InlineData(9, DiceQuizMode.Colors)]
    [InlineData(10, DiceQuizMode.Numbers)]
    [InlineData(11, DiceQuizMode.Words)]
    [InlineData(12, DiceQuizMode.AnimalSounds)]
    [InlineData(13, DiceQuizMode.Dice)]
    [InlineData(14, DiceQuizMode.Symbols)]
    [InlineData(15, DiceQuizMode.Colors)]
    [InlineData(16, DiceQuizMode.Numbers)]
    [InlineData(17, DiceQuizMode.Words)]
    [InlineData(18, DiceQuizMode.AnimalSounds)]
    [InlineData(19, DiceQuizMode.Dice)]
    [InlineData(20, DiceQuizMode.Symbols)]
    public async Task Modes_RotateAutomaticallyWithTheLevelNumber(int level, DiceQuizMode expected)
    {
        Assert.Equal(expected, DiceQuizLevelCatalog.ModeFor(level));

        var round = await _engine.CreateRoundAsync(level, PlayerKind.MainUser);

        Assert.Equal(expected, round.Mode);
        Assert.All(round.Items, i => Assert.Equal(expected, i.Mode));
    }

    [Fact]
    public void Modes_AreUndefinedOutsideTheTwentyLevels()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DiceQuizLevelCatalog.ModeFor(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => DiceQuizLevelCatalog.ModeFor(21));
    }

    [Fact]
    public void AnimalSounds_AreSixIconicAnimalsEachWithItsBundledRecording()
    {
        var sounds = DiceQuizItemPool.For(DiceQuizMode.AnimalSounds);

        Assert.Equal(["Hahn", "Hund", "Katze", "Kuh", "Schaf", "Pferd"], sounds.Select(s => s.Name));
        Assert.Equal(sounds.Count, sounds.Select(s => s.SoundAsset).Distinct().Count());
        var folder = Path.Combine(AppContext.BaseDirectory, "Sounds");
        Assert.Equal(
            sounds.Select(s => $"{s.Key}.ogg").Order(),
            Directory.GetFiles(folder, "*.ogg").Select(Path.GetFileName).Where(f => !f!.StartsWith("simon_", StringComparison.Ordinal) && !f.StartsWith("reaction_", StringComparison.Ordinal)).Order());
        foreach (var sound in sounds)
        {
            Assert.Equal($"games/sounds/{sound.Key}.ogg", sound.SoundAsset);
            var file = Path.Combine(folder, $"{sound.Key}.ogg");
            Assert.True(File.Exists(file), $"{sound.Name}: {file} is missing");
            var bytes = File.ReadAllBytes(file);
            Assert.True(bytes.Length > 4000, $"{sound.Name}: recording is too small");
            Assert.Equal("OggS", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.True(bytes.AsSpan().IndexOf("vorbis"u8) > 0, $"{sound.Name}: not Vorbis audio");
        }

        Assert.True(Directory.GetFiles(folder, "*.ogg").Sum(f => new FileInfo(f).Length) < 300 * 1024);
    }

    [Theory]
    [InlineData("rooster", "Kikeriki")]
    [InlineData("dog", "wuff")]
    [InlineData("cat", "Miau")]
    [InlineData("cow", "Muh")]
    [InlineData("sheep", "mäh")]
    [InlineData("horse", "Wiehern")]
    public async Task AnimalSounds_AcceptTheAnimalNameAndItsCall(string key, string call)
    {
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);
        var sounds = DiceQuizItemPool.For(DiceQuizMode.AnimalSounds);
        var animal = sounds.Single(s => s.Key == key);

        var byName = await matching.MatchItemsAsync(animal.Name, [animal.ToAnswerKey()], [], ItemOrder.Any);
        var byCall = await matching.MatchItemsAsync(call, [animal.ToAnswerKey()], [], ItemOrder.Any);
        var other = sounds.First(s => s.Key != key);
        var wrong = await matching.MatchItemsAsync(other.Name, [animal.ToAnswerKey()], [other.ToAnswerKey()], ItemOrder.Any);

        Assert.Equal(MatchOutcome.Matched, byName.Outcome);
        Assert.Equal(MatchOutcome.Matched, byCall.Outcome);
        Assert.Equal(0, wrong.Hits);
    }

    [Fact]
    public void ProfileCatalog_HasOneHundredQuestionsInAllEightCategoriesWithFieldsAndIntervals()
    {
        var all = ProfileQuestionCatalog.All;

        Assert.Equal(100, all.Count);
        Assert.Equal(100, all.Select(q => q.Id).Distinct().Count());
        Assert.Equal(Enum.GetValues<ProfileQuestionCategory>().Order(), all.Select(q => q.Category).Distinct().Order());
        Assert.All(all, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.QuestionText));
            Assert.False(string.IsNullOrWhiteSpace(q.ProfileField));
            Assert.True(q.RepetitionIntervalDays > 0);
        });
    }

    [Fact]
    public void EverydayCatalog_HasThreeHundredDistinctAnswerableQuestions()
    {
        var all = EverydayQuestionCatalog.All;

        Assert.Equal(300, all.Count);
        Assert.Equal(300, all.Select(q => q.Text).Distinct().Count());
        Assert.Equal(Enum.GetValues<EverydayTopic>().Order(), all.Select(q => q.Topic).Distinct().Order());
        Assert.All(all, q =>
        {
            Assert.True(q.Options.Count >= 2);
            Assert.True(q.CorrectIndex is null || q.CorrectIndex < q.Options.Count);
        });
    }

    [Theory]
    [InlineData(DiceQuizMode.Dice, 6)]
    [InlineData(DiceQuizMode.Symbols, 10)]
    [InlineData(DiceQuizMode.Colors, 8)]
    [InlineData(DiceQuizMode.Numbers, 10)]
    [InlineData(DiceQuizMode.Words, 12)]
    [InlineData(DiceQuizMode.AnimalSounds, 6)]
    public void Items_AreDrawnDeterministicallyForEveryMode(DiceQuizMode mode, int poolSize)
    {
        var level = DiceQuizLevelCatalog.Get(20);

        var first = DiceQuizRound.CreateItems(level, mode, 1234);
        var again = DiceQuizRound.CreateItems(level, mode, 1234);

        Assert.Equal(poolSize, DiceQuizItemPool.For(mode).Count);
        Assert.Equal(first, again);
        Assert.Equal(mode == DiceQuizMode.Numbers ? 5 : 4, first.Count);
        if (!DiceQuizItemPool.AllowsRepeats(mode))
        {
            Assert.Equal(first.Count, first.Distinct().Count());
        }

        if (mode == DiceQuizMode.AnimalSounds)
        {
            Assert.All(first, i => Assert.StartsWith("games/sounds/", i.SoundAsset, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task MainUser_GetsDueProfileQuestionsBesideEverydayQuestions()
    {
        var round = await _engine.CreateRoundAsync(19, PlayerKind.MainUser);

        Assert.Equal(8, round.Questions.Count);
        Assert.Equal(2, round.Questions.Count(q => q.IsProfile));
        Assert.Equal(["P001", "P002"], round.Questions.Where(q => q.IsProfile).Select(q => q.Id));
    }

    [Fact]
    public async Task Guest_GetsOnlyEverydayQuestionsAndNeverStoresProfileAnswers()
    {
        var round = await _engine.CreateRoundAsync(19, PlayerKind.Guest);
        Assert.DoesNotContain(round.Questions, q => q.IsProfile);

        round.Phase = DiceQuizPhase.Distracting;
        while (round.Phase == DiceQuizPhase.Distracting)
        {
            await _engine.AnswerQuestionAsync(round, "ja", PlayerKind.Guest);
        }

        var recall = await _engine.EvaluateRecallAsync(round, string.Join(' ', round.Items.Select(i => i.Name)));
        await _engine.CompleteRoundAsync(round, PlayerKind.Guest, recall);

        Assert.Empty(await _db.ProfileAnswers.GetLastAnsweredAsync());
        Assert.Empty(await _db.DiceQuizRounds.GetRecentAsync(10));
    }

    [Fact]
    public async Task ProfileAnswers_AreKeptForTheMainUserAndRepeatedAnswersComparedSilently()
    {
        var first = await _engine.CreateRoundAsync(1, PlayerKind.MainUser);
        first.Phase = DiceQuizPhase.Distracting;
        first.QuestionIndex = first.Questions.ToList().FindIndex(q => q.IsProfile);
        await _engine.AnswerQuestionAsync(first, "Maria", PlayerKind.MainUser);

        _time.Advance(TimeSpan.FromDays(61));
        var second = new DiceQuizRound(DiceQuizLevelCatalog.Get(1), DiceQuizMode.Dice, 2, [DiceQuizQuestion.FromId("P001")])
        {
            Phase = DiceQuizPhase.Distracting
        };
        var feedback = await _engine.AnswerQuestionAsync(second, "Ich heiße Maria.", PlayerKind.MainUser);

        Assert.Equal(DiceQuizFeedback.Thanks, feedback.Kind);
        Assert.Equal((1, 1), (second.ProfileCompared, second.ProfileConsistent));
        Assert.Equal(1.0, (await _engine.GetInsightsAsync()).ProfileStability);
    }

    [Fact]
    public async Task EverydayAnswers_GetFriendlyFeedbackAndUnrecognizedOnesAreDiscarded()
    {
        var question = EverydayQuestionCatalog.All.First(q => q.IsYesNo && q.CorrectIndex == 0);
        var round = new DiceQuizRound(DiceQuizLevelCatalog.Get(1), DiceQuizMode.Dice, 1, [DiceQuizQuestion.FromId(question.Id), DiceQuizQuestion.FromId(question.Id), DiceQuizQuestion.FromId(question.Id)])
        {
            Phase = DiceQuizPhase.Distracting
        };

        Assert.Equal(DiceQuizFeedback.Right, (await _engine.AnswerQuestionAsync(round, "ja, freilich", PlayerKind.MainUser)).Kind);
        Assert.Equal(DiceQuizFeedback.Wrong, (await _engine.AnswerQuestionAsync(round, "glaube nicht", PlayerKind.MainUser)).Kind);
        Assert.Equal(DiceQuizFeedback.NotRecognized, (await _engine.AnswerQuestionAsync(round, "hmm", PlayerKind.MainUser)).Kind);
        Assert.Equal(DiceQuizPhase.Recalling, round.Phase);
    }

    [Fact]
    public async Task Recall_MatchesTypedSpokenOrTappedAnswersAndScoresTheHitRate()
    {
        var round = new DiceQuizRound(DiceQuizLevelCatalog.Get(5), DiceQuizMode.Symbols, 77, []);
        var names = round.Items.Select(i => i.Name).ToList();

        var all = await _engine.EvaluateRecallAsync(round, string.Join(" und ", names));
        var half = await _engine.EvaluateRecallAsync(round, names[0]);
        var unknown = await _engine.EvaluateRecallAsync(round, "weiß ich nicht mehr");

        Assert.Equal((MatchOutcome.Matched, 100.0), (all.Outcome, DiceQuizScoring.Calculate(all).ScoreValue));
        Assert.Equal(50.0, DiceQuizScoring.Calculate(half).ScoreValue);
        Assert.Equal((MatchOutcome.Unknown, 0.0), (unknown.Outcome, DiceQuizScoring.Calculate(unknown).ScoreValue));
    }

    [Fact]
    public async Task Recall_OfDiceAcceptsNumberWordsInAnyOrder()
    {
        var round = new DiceQuizRound(DiceQuizLevelCatalog.Get(10), DiceQuizMode.Dice, 5, []);
        var spoken = string.Join(" und ", round.Items.Reverse().Select(i => new[] { "", "eins", "zwei", "drei", "vier", "fünf", "sechs" }[i.Value]));

        Assert.Equal(MatchOutcome.Matched, (await _engine.EvaluateRecallAsync(round, spoken)).Outcome);
    }

    [Fact]
    public async Task Round_IsKeptAndRestoredWithItsProgress()
    {
        var round = await _engine.CreateRoundAsync(13, PlayerKind.MainUser);
        round.Phase = DiceQuizPhase.Distracting;
        round.QuestionIndex = 3;

        var restored = _engine.Restore(round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(40), Now.UtcDateTime, Now.UtcDateTime));

        Assert.Equal(round.Items, restored.Items);
        Assert.Equal(round.Questions.Select(q => q.Id), restored.Questions.Select(q => q.Id));
        Assert.Equal((DiceQuizMode.Dice, DiceQuizPhase.Distracting, 3), (restored.Mode, restored.Phase, restored.QuestionIndex));
        Assert.Throws<FormatException>(() => _engine.Restore(new GameSession { QuizType = QuizType.DiceQuiz, DifficultyLevel = 1, BoardState = "x" }));
    }

    [Fact]
    public async Task DistractionResistance_ComparesRoundsWithManyAndFewQuestionsSilently()
    {
        foreach (var (level, accuracy) in new[] { (1, 1.0), (3, 0.9), (9, 0.5), (19, 0.5) })
        {
            var round = new DiceQuizRound(DiceQuizLevelCatalog.Get(level), DiceQuizMode.Dice, 1, Enumerable.Repeat(DiceQuizQuestion.FromId("E001"), DiceQuizLevelCatalog.Get(level).DistractorCount).ToList());
            await _engine.CompleteRoundAsync(round, PlayerKind.MainUser, new ListMatchResult(MatchOutcome.Rejected, (int)(accuracy * 10), 10));
        }

        var insights = await _engine.GetInsightsAsync();

        Assert.Equal(0.5, insights.DistractionResistance);
        Assert.Null(DiceQuizInsights.CalculateDistractionResistance([(3, 1.0)]));
    }
}
