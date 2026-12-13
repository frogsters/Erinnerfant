using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class TamagotchiServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeScoreRepository _scores = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeSettingsService _settings = new();

    [Fact]
    public void Window_IsFortyEightHoursByDefault() => Assert.Equal(TimeSpan.FromHours(48), new TamagotchiOptions().Window);

    [Fact]
    public async Task EverydayActivity_WithinTheWindow_MakesTheElephantHappy()
    {
        AddCall(Now.AddHours(-3), seconds: 300);
        AddCall(Now.AddHours(-30), seconds: 120);
        Add(DataPoolSourceKind.Place, Now.AddHours(-5));
        Add(DataPoolSourceKind.Place, Now.AddHours(-20));
        Add(DataPoolSourceKind.Event, Now.AddHours(-2), EventSource.Voice);
        Add(DataPoolSourceKind.Event, Now.AddHours(-26), EventSource.Manual);
        _scores.Scores.Add(Round(Now.AddHours(-1), minutes: 25, scoreValue: 5));

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(TamagotchiMood.Overjoyed, status.Mood);
        Assert.Equal((2, 2, 2), (status.CallsCount, status.PlacesCount, status.DiaryCount));
        Assert.Equal(25, status.GameMinutes, 3);
        Assert.Equal(1, status.FulfillmentRatio, 3);
    }

    [Fact]
    public async Task ActivityOlderThanTheWindow_DoesNotCount()
    {
        AddCall(Now.AddHours(-49), seconds: 300);
        Add(DataPoolSourceKind.Place, Now.AddHours(-50));
        _scores.Scores.Add(Round(Now.AddHours(-49), minutes: 30, scoreValue: 100));

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(TamagotchiActivity.None, status.Activity);
        Assert.Equal(TamagotchiMood.Angry, status.Mood);
    }

    [Fact]
    public async Task QuizScores_DoNotChangeTheMood_ButPlayTimeDoes()
    {
        _scores.Scores.Add(Round(Now.AddHours(-1), minutes: 2, scoreValue: 100, accuracy: 1));
        var perfect = await CreateService().GetStatusAsync();

        _scores.Scores.Clear();
        _scores.Scores.Add(Round(Now.AddHours(-1), minutes: 2, scoreValue: 0, accuracy: 0));
        var failed = await CreateService().GetStatusAsync();

        Assert.Equal(perfect, failed with { Categories = perfect.Categories });
        Assert.Equal(perfect.Categories, failed.Categories);

        _scores.Scores.Add(Round(Now.AddHours(-2), minutes: 20, scoreValue: 0, accuracy: 0));
        var longer = await CreateService().GetStatusAsync();

        Assert.True(longer.FulfillmentRatio > failed.FulfillmentRatio);
        Assert.Equal(22, longer.GameMinutes, 3);
    }

    [Fact]
    public async Task ExcludedShortMissedAndUnknownCalls_DoNotFeedTheElephant()
    {
        AddCall(Now.AddHours(-1), seconds: 300, excluded: true);
        AddCall(Now.AddHours(-2), seconds: 20);
        AddCall(Now.AddHours(-3), seconds: 300, direction: CallDirection.Missed);
        AddCall(Now.AddHours(-4), seconds: 300, knownContact: false);
        AddCall(Now.AddHours(-5), seconds: 90);

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(1, status.CallsCount);
    }

    [Fact]
    public async Task ExcludedPlacesAndCalendarEntries_DoNotCount()
    {
        Add(DataPoolSourceKind.Place, Now.AddHours(-1), excluded: true);
        Add(DataPoolSourceKind.Place, Now.AddHours(-2));
        Add(DataPoolSourceKind.Event, Now.AddHours(-3), EventSource.Calendar);
        Add(DataPoolSourceKind.Event, Now.AddHours(-4), EventSource.CallLog);

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(1, status.PlacesCount);
        Assert.Equal(1, status.DiaryCount);
    }

    [Fact]
    public async Task DisabledFeaturesAndFailedSources_DoNotStarveTheElephant()
    {
        _features.Disabled.Add(FeatureNames.Games);
        _features.Disabled.Add(FeatureNames.DailyLog);
        _pool.FailedSources = [DataPoolSourceKind.Place];
        AddCall(Now.AddHours(-1), seconds: 300);
        AddCall(Now.AddHours(-2), seconds: 300);

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(TamagotchiMood.Overjoyed, status.Mood);
        Assert.Equal([TamagotchiCategory.Calls], status.Categories.Where(c => c.IsAvailable).Select(c => c.Category));
    }

    [Fact]
    public async Task UnreadableGameHistory_LeavesThePlayTimeOut()
    {
        _scores.Failure = new InvalidOperationException("broken");
        AddCall(Now.AddHours(-1), seconds: 300);

        var status = await CreateService().GetStatusAsync();

        Assert.False(status.For(TamagotchiCategory.Games).IsAvailable);
        Assert.Equal(0, status.GameMinutes);
    }

    [Fact]
    public async Task WithoutTheGrumpyMood_NeglectOnlyMakesTheElephantSad()
    {
        _settings.Save(new AppSettings(TamagotchiAllowGrumpyMood: false));

        var status = await CreateService().GetStatusAsync();

        Assert.Equal(TamagotchiMood.Sad, status.Mood);
    }

    [Fact]
    public async Task DataPool_IsAskedForTheDaysOfTheWindow()
    {
        await CreateService().GetStatusAsync();

        Assert.Equal(new DataPoolRange(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 11)), Assert.Single(_pool.Ranges));
    }

    private TamagotchiService CreateService() => new(
        _pool, _scores, _features, _settings, new FixedTimeProvider(Now), new TamagotchiOptions(), NullLogger<TamagotchiService>.Instance);

    private void AddCall(DateTimeOffset at, int seconds, bool excluded = false, CallDirection direction = CallDirection.Incoming, bool knownContact = true) =>
        _pool.Add(Entry(DataPoolSourceKind.Call, at) with
        {
            Duration = TimeSpan.FromSeconds(seconds),
            CallDirection = direction,
            RelatedContactId = knownContact ? Guid.NewGuid() : null,
            IsExcludedFromScoring = excluded
        });

    private void Add(DataPoolSourceKind kind, DateTimeOffset at, EventSource? source = null, bool excluded = false) =>
        _pool.Add(Entry(kind, at) with { EventSource = source, IsExcludedFromScoring = excluded });

    private static DataPoolEntry Entry(DataPoolSourceKind kind, DateTimeOffset at) => new()
    {
        Kind = kind,
        SourceEntityId = Guid.NewGuid(),
        TimestampUtc = at.UtcDateTime,
        LocalTime = at.UtcDateTime,
        Title = kind.ToString()
    };

    private static ScoreEntry Round(DateTimeOffset at, double minutes, double scoreValue, double accuracy = 0.5) => new()
    {
        Id = Guid.NewGuid(),
        RecordedAtUtc = at.UtcDateTime,
        DurationSeconds = minutes * 60,
        ScoreValue = scoreValue,
        Accuracy = accuracy,
        SourceType = ScoreSourceType.Quiz,
        QuizType = QuizType.ImagePuzzle
    };

    private sealed class FakeScoreRepository : IScoreRepository
    {
        public List<ScoreEntry> Scores { get; } = new();

        public Exception? Failure { get; set; }

        public Task AddScoreAsync(ScoreEntry entry) => throw new NotSupportedException();

        public Task AddAbortAsync(GameAbortEntry entry) => throw new NotSupportedException();

        public Task<IReadOnlyList<ScoreEntry>> GetScoresAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            Failure is not null
                ? Task.FromException<IReadOnlyList<ScoreEntry>>(Failure)
                : Task.FromResult<IReadOnlyList<ScoreEntry>>(Scores.Where(s => s.RecordedAtUtc >= fromUtc && (includeExcluded || !s.IsExcludedFromScoring)).ToList());

        public Task<IReadOnlyList<ScoreEntry>> GetLatestScoresAsync(QuizType quizType, int count) => throw new NotSupportedException();

        public Task<IReadOnlyList<GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            throw new NotSupportedException();

        public Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded) => throw new NotSupportedException();
    }
}
