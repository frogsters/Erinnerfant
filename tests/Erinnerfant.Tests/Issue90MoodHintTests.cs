using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The mood hint (issue #90) through the real worker, producer and card system on SQLite in UTC+1: one card per day
/// while the elephant is sad or grumpy, naming the weakest activity, retired when it is happy again.
/// </summary>
public sealed class Issue90MoodHintTests : IAsyncLifetime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
    private static readonly DateOnly Today = new(2026, 12, 13);
    private static readonly HashSet<TamagotchiCategory> AllCategories = Enum.GetValues<TamagotchiCategory>().ToHashSet();

    private readonly TestDatabase _db = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly FixedTimeProvider _time = new(Local(Today, 10, 0), Zone);
    private readonly FakeTamagotchi _tamagotchi = new();
    private readonly MemoryMoodHintState _state = new();
    private readonly CardService _cards;
    private readonly ProactiveWorkerService _worker;

    public Issue90MoodHintTests()
    {
        _cards = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
        var producer = new MoodHintCardProducer(_tamagotchi, _cards, _db.Scores, _state);
        _worker = new ProactiveWorkerService(
            [producer], _cards, _db.ProactiveDeliveries, new FakeSettingsService(), new ProactiveWorkerOptions(), _time, NullLogger<ProactiveWorkerService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ASadOrGrumpyElephant_GetsOneTaskCard(bool grumpy)
    {
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 5), 0, allowGrumpy: grumpy);
        if (grumpy)
        {
            _tamagotchi.Status = Status(TamagotchiActivity.None, 0, allowGrumpy: true);
        }

        Assert.Equal(grumpy ? TamagotchiMood.Angry : TamagotchiMood.Sad, _tamagotchi.Status.Mood);
        await _worker.RunAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardType.MoodHint, card.CardType);
        Assert.Equal(MoodHintCardProducer.CreateKey(Today), card.SourceKey);
        Assert.Equal(grumpy ? AppResources.MoodHintAngryTitle : AppResources.MoodHintSadTitle, card.Title);
    }

    [Fact]
    public async Task AHappyElephant_GetsNoCard()
    {
        _tamagotchi.Status = Status(new TamagotchiActivity(2, 2, 2, 20), 2, allowGrumpy: true);
        Assert.Equal(TamagotchiMood.Happy, _tamagotchi.Status.Mood);

        await _worker.RunAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task TheCard_NamesTheWeakestActivityAndLeadsToTheLeastRecentlyPlayedGame()
    {
        // Only games are empty; the other activities are fed.
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 0), 0, allowGrumpy: true);
        var played = Local(Today, 9, 0).UtcDateTime;
        foreach (var definition in QuizCatalog.All.Where(d => d.QuizType != QuizType.FindHugo))
        {
            await _db.Scores.AddScoreAsync(new ScoreEntry { Id = Guid.NewGuid(), QuizType = definition.QuizType, RecordedAtUtc = played, DurationSeconds = 60 });
        }

        await _worker.RunAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(nameof(TamagotchiCategory.Games), card.Category);
        Assert.Equal(ProactiveCardAction.OpenPage, card.PrimaryAction);
        Assert.Equal(Routes.FindHugo, card.PrimaryActionPayload);
        Assert.Contains(AppResources.GamesFindHugoTitle, card.DetailText, StringComparison.Ordinal);
        Assert.DoesNotContain("{0}", card.DetailText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TamagotchiCategory.Calls, ProactiveCardAction.OpenPage)]
    [InlineData(TamagotchiCategory.Places, ProactiveCardAction.Navigate)]
    [InlineData(TamagotchiCategory.Diary, ProactiveCardAction.Navigate)]
    public async Task TheCard_LeadsStraightToTheWeakestActivity(TamagotchiCategory weakest, ProactiveCardAction action)
    {
        var activity = new TamagotchiActivity(
            weakest == TamagotchiCategory.Calls ? 0 : 1,
            weakest == TamagotchiCategory.Places ? 0 : 1,
            weakest == TamagotchiCategory.Diary ? 0 : 1,
            10);
        _tamagotchi.Status = Status(activity, 0, allowGrumpy: true);

        await _worker.RunAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(weakest.ToString(), card.Category);
        Assert.Equal(action, card.PrimaryAction);
        Assert.Equal(
            weakest switch
            {
                TamagotchiCategory.Calls => Routes.Contacts,
                TamagotchiCategory.Places => Routes.PlacesOverview,
                _ => Routes.LogEvent
            },
            card.PrimaryActionPayload);
    }

    [Fact]
    public async Task ADisabledActivity_IsNeverNamedAsTheWeakest()
    {
        // Games are off, so the empty games do not count; calls are the weakest available activity.
        var available = new HashSet<TamagotchiCategory> { TamagotchiCategory.Calls, TamagotchiCategory.Places, TamagotchiCategory.Diary };
        _tamagotchi.Status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(0, 1, 2, 0), available, new TamagotchiOptions(), true);

        await _worker.RunAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(nameof(TamagotchiCategory.Calls), card.Category);
    }

    [Fact]
    public async Task RerunsOnTheSameDay_CreateNoSecondCard()
    {
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 0), 0, allowGrumpy: true);
        await _worker.RunAsync();
        var first = Assert.Single(await _cards.GetVisibleCardsAsync());

        foreach (var hour in new[] { 12, 15, 18 })
        {
            _time.Now = Local(Today, hour, 0);
            await _worker.RunAsync();
        }

        var only = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(first.Id, only.Id);
        Assert.Equal(first.DetailText, only.DetailText);
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task AHappyElephantAgain_RetiresTheCardAndWithdrawsItsNotification()
    {
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 0), 0, allowGrumpy: true);
        await _worker.RunAsync();
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());

        _tamagotchi.Status = Status(new TamagotchiActivity(2, 2, 2, 20), 0, allowGrumpy: true);
        _time.Now = Local(Today, 12, 0);
        await _worker.RunAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Contains(card.Id, _alerts.Withdrawn);

        // Sad again on the same day: still at most one mood hint per day.
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 0), 0, allowGrumpy: true);
        _time.Now = Local(Today, 15, 0);
        await _worker.RunAsync();
        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task TheNextDay_ReplacesYesterdaysCardWithADifferentText()
    {
        _tamagotchi.Status = Status(new TamagotchiActivity(1, 1, 1, 0), 0, allowGrumpy: true);
        await _worker.RunAsync();
        var yesterday = Assert.Single(await _cards.GetVisibleCardsAsync());

        _time.Now = Local(Today.AddDays(1), 10, 0);
        await _worker.RunAsync();

        var today = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.NotEqual(yesterday.Id, today.Id);
        Assert.NotEqual(yesterday.DetailText, today.DetailText);
        Assert.Contains(yesterday.Id, _alerts.Withdrawn);
    }

    [Fact]
    public void ConsecutiveVariants_DifferAndCycleThroughAllTexts()
    {
        foreach (var mood in new[] { TamagotchiMood.Sad, TamagotchiMood.Angry })
        {
            foreach (var category in AllCategories)
            {
                var count = MoodHintTexts.CountVariants(mood, category);
                Assert.True(count >= 5);
                int? last = null;
                var seen = new HashSet<string>();
                string? previous = null;
                for (var i = 0; i < count; i++)
                {
                    var variant = MoodHintTexts.NextVariant(last, count);
                    var text = MoodHintTexts.GetText(mood, category, variant, "Bildpuzzle");
                    Assert.NotEqual(previous, text);
                    seen.Add(text);
                    previous = text;
                    last = variant;
                }

                Assert.Equal(count, seen.Count);
                Assert.Equal(0, MoodHintTexts.NextVariant(last, count));
            }
        }
    }

    [Fact]
    public void SadAndGrumpyTexts_DifferForEveryCategory()
    {
        foreach (var category in AllCategories)
        {
            var sad = Enumerable.Range(0, 5).Select(i => MoodHintTexts.GetText(TamagotchiMood.Sad, category, i, "Bildpuzzle"));
            var angry = Enumerable.Range(0, 5).Select(i => MoodHintTexts.GetText(TamagotchiMood.Angry, category, i, "Bildpuzzle")).ToHashSet();
            Assert.DoesNotContain(sad, angry.Contains);
        }
    }

    private static TamagotchiStatus Status(TamagotchiActivity activity, int _, bool allowGrumpy) =>
        TamagotchiMoodCalculator.Calculate(activity, AllCategories, new TamagotchiOptions(), allowGrumpy);

    private static DateTimeOffset Local(DateOnly day, int hour, int minute) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(1));

    private sealed class FakeTamagotchi : ITamagotchiService
    {
        public TamagotchiStatus Status { get; set; } = Status(new TamagotchiActivity(2, 2, 2, 20), 0, true);

        public Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Task.FromResult(Status);
    }

    private sealed class MemoryMoodHintState : IMoodHintStateStore
    {
        private readonly Dictionary<TamagotchiCategory, int> _last = [];
        private readonly Dictionary<TamagotchiCategory, (DateOnly Day, int Variant)> _prepared = [];

        public int? GetLastVariant(TamagotchiCategory category) => _last.TryGetValue(category, out var v) ? v : null;

        public DateOnly? GetPreparedDay(TamagotchiCategory category) => _prepared.TryGetValue(category, out var p) ? p.Day : null;

        public int? GetPreparedVariant(TamagotchiCategory category, DateOnly day) =>
            _prepared.TryGetValue(category, out var p) && p.Day == day ? p.Variant : null;

        public void SetPreparedVariant(TamagotchiCategory category, DateOnly day, int variant) => _prepared[category] = (day, variant);

        public void CommitPreparedVariant(TamagotchiCategory category, DateOnly day)
        {
            if (GetPreparedVariant(category, day) is { } variant)
            {
                _last[category] = variant;
                _prepared.Remove(category);
            }
        }
    }
}
