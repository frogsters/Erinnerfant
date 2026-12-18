using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Gamification;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Old open tasks cap the elephant's mood at sad (issue #111).</summary>
public class Issue111OldOpenTaskMoodTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly TamagotchiOptions Options = new();
    private static readonly HashSet<TamagotchiCategory> All = [.. Enum.GetValues<TamagotchiCategory>()];

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeTaskCards _cards = new();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void UpToTwoOldOpenTasks_LeaveHappyAndOverjoyedUnchanged(int oldOpenTasks)
    {
        Assert.Equal(TamagotchiMood.Happy, Calculate(new TamagotchiActivity(2, 2, 0, 0), oldOpenTasks).Mood);
        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(new TamagotchiActivity(2, 2, 2, 20), oldOpenTasks).Mood);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(21)]
    public void FromThreeOldOpenTasks_HappyAndOverjoyedBecomeSad(int oldOpenTasks)
    {
        Assert.Equal(TamagotchiMood.Happy, Calculate(new TamagotchiActivity(2, 2, 0, 0), 0).Mood);
        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(new TamagotchiActivity(2, 2, 2, 20), 0).Mood);

        Assert.Equal(TamagotchiMood.Sad, Calculate(new TamagotchiActivity(2, 2, 0, 0), oldOpenTasks).Mood);
        Assert.Equal(TamagotchiMood.Sad, Calculate(new TamagotchiActivity(2, 2, 2, 20), oldOpenTasks).Mood);
    }

    [Fact]
    public void OldOpenTasks_DoNotMakeASadElephantAngry_AndLeaveAngryAlone()
    {
        Assert.Equal(TamagotchiMood.Sad, Calculate(new TamagotchiActivity(1, 1, 0, 0), 21).Mood);
        Assert.Equal(TamagotchiMood.Angry, Calculate(new TamagotchiActivity(0, 0, 0, 0), 21).Mood);
    }

    [Fact]
    public async Task Service_TwoOldOpenTasks_LeaveTheHappyElephantHappy()
    {
        FeedCallsAndPlaces();
        _cards.AddOpen(2, Now.AddHours(-49));

        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(21)]
    public async Task Service_FromThreeOldOpenTasks_TheElephantIsSadThoughCallsAndPlacesAreFulfilled(int oldOpenTasks)
    {
        FeedCallsAndPlaces();
        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);

        _cards.AddOpen(oldOpenTasks, Now.AddHours(-49));

        Assert.Equal(TamagotchiMood.Sad, (await CreateService().GetStatusAsync()).Mood);
    }

    [Fact]
    public async Task Service_YoungOpenTasks_DoNotCapTheMood()
    {
        FeedCallsAndPlaces();
        _cards.AddOpen(21, Now.AddHours(-47));
        _cards.AddOpen(3, Now.AddHours(-48));

        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);
    }

    [Theory]
    [InlineData(ProactiveCardStatus.Completed)]
    [InlineData(ProactiveCardStatus.Dismissed)]
    [InlineData(ProactiveCardStatus.Parked)]
    public async Task Service_CompletedDismissedAndParkedOldTasks_DoNotCount(ProactiveCardStatus status)
    {
        FeedCallsAndPlaces();
        _cards.Add(21, Now.AddHours(-72), status, parkedUntilUtc: status == ProactiveCardStatus.Parked ? Now.AddHours(2) : null);
        _cards.AddOpen(2, Now.AddHours(-72));

        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);
    }

    [Fact]
    public async Task Service_ParkedOldTaskThatReturned_CountsAgain()
    {
        FeedCallsAndPlaces();
        _cards.Add(3, Now.AddHours(-72), ProactiveCardStatus.Parked, parkedUntilUtc: Now.AddHours(-1));

        Assert.Equal(TamagotchiMood.Sad, (await CreateService().GetStatusAsync()).Mood);
    }

    [Fact]
    public async Task Service_InDemoMode_UsesTheShorterDemoWindow()
    {
        var window = TamagotchiOptions.DemoMode.Window;
        FeedCallsAndPlaces(Now - (window / 2));
        _cards.AddOpen(3, Now - window - TimeSpan.FromSeconds(10));
        var demo = new FakeDemoModeService { IsEnabled = true };

        // Without the demo mode the same tasks are younger than 48 hours.
        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);
        Assert.Equal(TamagotchiMood.Sad, (await CreateService(demo).GetStatusAsync()).Mood);
    }

    [Fact]
    public async Task Service_UnreadableTasks_DoNotCapTheMood()
    {
        FeedCallsAndPlaces();
        _cards.Failure = new InvalidOperationException("broken");

        Assert.Equal(TamagotchiMood.Happy, (await CreateService().GetStatusAsync()).Mood);
    }

    private static TamagotchiStatus Calculate(TamagotchiActivity activity, int oldOpenTasks) =>
        TamagotchiMoodCalculator.Calculate(activity, All, Options, allowGrumpyMood: true, oldOpenTasks);

    private TamagotchiService CreateService(FakeDemoModeService? demo = null) => new(
        _pool,
        new EmptyScoreRepository(),
        new FakeFeatureFlagService(),
        new FakeSettingsService(),
        new FixedTimeProvider(Now),
        Options,
        NullLogger<TamagotchiService>.Instance,
        demo,
        _cards);

    private void FeedCallsAndPlaces(DateTimeOffset? at = null)
    {
        var when = at ?? Now.AddHours(-3);
        for (var i = 0; i < 2; i++)
        {
            _pool.Add(Entry(DataPoolSourceKind.Call, when) with
            {
                Duration = TimeSpan.FromMinutes(5),
                CallDirection = CallDirection.Incoming,
                RelatedContactId = Guid.NewGuid()
            });
            _pool.Add(Entry(DataPoolSourceKind.Place, when));
        }
    }

    private static DataPoolEntry Entry(DataPoolSourceKind kind, DateTimeOffset at) => new()
    {
        Kind = kind,
        SourceEntityId = Guid.NewGuid(),
        TimestampUtc = at.UtcDateTime,
        LocalTime = at.UtcDateTime,
        Title = kind.ToString()
    };

    /// <summary>Task cards as stored; the visible list returns every card, so the service's own visibility check is tested.</summary>
    private sealed class FakeTaskCards : ICardService
    {
        private readonly List<ProactiveCard> _stored = [];

        public event EventHandler? CardsChanged
        {
            add { }
            remove { }
        }

        public Exception? Failure { get; set; }

        public void AddOpen(int count, DateTimeOffset createdAt) => Add(count, createdAt, ProactiveCardStatus.Active, null);

        public void Add(int count, DateTimeOffset createdAt, ProactiveCardStatus status, DateTimeOffset? parkedUntilUtc)
        {
            for (var i = 0; i < count; i++)
            {
                _stored.Add(new ProactiveCard
                {
                    Id = Guid.NewGuid(),
                    Title = "Aufgabe",
                    Status = status,
                    CreatedAtUtc = createdAt.UtcDateTime,
                    ParkedUntilUtc = parkedUntilUtc?.UtcDateTime
                });
            }
        }

        public Task<IReadOnlyList<ProactiveCard>> GetVisibleCardsAsync() =>
            Failure is not null
                ? Task.FromException<IReadOnlyList<ProactiveCard>>(Failure)
                : Task.FromResult<IReadOnlyList<ProactiveCard>>(_stored.ToList());

        public Task<ProactiveCard> PublishAsync(ProactiveCard card, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProactiveCard> RenewAsync(ProactiveCard card, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProactiveCard?> GetAsync(Guid cardId) => throw new NotSupportedException();

        public Task<ProactiveCard?> FindBySourceKeyAsync(string sourceKey) => throw new NotSupportedException();

        public Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc) => throw new NotSupportedException();

        public Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc) => throw new NotSupportedException();

        public Task DismissAsync(Guid cardId) => throw new NotSupportedException();

        public Task ParkAsync(Guid cardId, TimeSpan? duration = null) => throw new NotSupportedException();

        public Task<bool> RestoreAsync(Guid cardId) => throw new NotSupportedException();

        public Task CompleteAsync(Guid cardId) => throw new NotSupportedException();

        public Task<int> RetireAsync(ProactiveCardType cardType, IReadOnlyCollection<string> currentSourceKeys) => throw new NotSupportedException();
    }

    private sealed class EmptyScoreRepository : Erinnerfant.Data.IScoreRepository
    {
        public Task AddScoreAsync(ScoreEntry entry) => throw new NotSupportedException();

        public Task AddAbortAsync(GameAbortEntry entry) => throw new NotSupportedException();

        public Task<IReadOnlyList<ScoreEntry>> GetScoresAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            Task.FromResult<IReadOnlyList<ScoreEntry>>([]);

        public Task<IReadOnlyList<ScoreEntry>> GetLatestScoresAsync(QuizType quizType, int count) => throw new NotSupportedException();

        public Task<IReadOnlyList<GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            throw new NotSupportedException();

        public Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded) => throw new NotSupportedException();
    }
}
