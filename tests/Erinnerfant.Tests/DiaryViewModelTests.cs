using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Proactive;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DiaryViewModelTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly TestDatabase _db = new();
    private readonly FakeDataPoolService _pool = new();
    private readonly FakeContactReminders _reminders = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
    private readonly CardService _cards;
    private readonly DiaryViewModel _diary;

    public DiaryViewModelTests()
    {
        var time = _time;
        var timeline = new DiaryTimelineViewModel(_pool, time, NullLogger<DiaryTimelineViewModel>.Instance);
        _cards = new CardService(new InMemoryCardRepository(), _alerts, time, NullLogger<CardService>.Instance);
        var producer = new ContactReminderCardProducer(_reminders, _db.Contacts, _pool, new FixedRandomProvider(0.5));
        var worker = new ProactiveWorkerService(
            [producer], _cards, _db.ProactiveDeliveries, new FakeSettingsService(), new ProactiveWorkerOptions(), time, NullLogger<ProactiveWorkerService>.Instance);
        _diary = new DiaryViewModel(timeline, worker, new FakeNavigation(), NullLogger<DiaryViewModel>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Load_ShowsTheTimelineOfToday()
    {
        _pool.Add(Today, "Spaziergang", 9);

        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(Today, _diary.Timeline.SelectedDay);
        Assert.Equal("Spaziergang", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public async Task Load_StillLetsTheProactiveWorkerDeliverDueHints()
    {
        _reminders.Reminders.Add(new ContactReminder(Guid.NewGuid(), "Anna", "Ruf doch Anna an."));

        await _diary.LoadCommand.ExecuteAsync(null);

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal("Anna", card.Title);
    }

    [Fact]
    public async Task Load_WithFailingReminders_StillShowsTheTimeline()
    {
        _reminders.Failure = new InvalidOperationException("broken");
        _pool.Add(Today, "Arzt", 10);

        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Arzt", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public void DiaryViewModel_NoLongerExposesTheTaskCards()
    {
        Assert.DoesNotContain(typeof(DiaryViewModel).GetProperties(), p => p.PropertyType == typeof(CardFeedViewModel));
        Assert.DoesNotContain(
            typeof(DiaryViewModel).GetConstructors().SelectMany(c => c.GetParameters()),
            p => p.ParameterType == typeof(CardFeedViewModel));
    }

    [Fact]
    public void CreateLocation_NamesTheDiaryRouteAndTheDay()
    {
        Assert.Equal($"{Routes.Diary}?day=2026-12-09", DiaryViewModel.CreateLocation(new DateOnly(2026, 12, 9)));
    }

    [Fact]
    public void TryGetDay_ReadsTheDayOfACreatedLocation()
    {
        var query = new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2026-12-09" };

        Assert.True(DiaryViewModel.TryGetDay(query, out var day));
        Assert.Equal(new DateOnly(2026, 12, 9), day);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("09.12.2026")]
    [InlineData("gestern")]
    public void TryGetDay_IgnoresMissingOrInvalidDays(string? value)
    {
        var query = new Dictionary<string, object>();
        if (value is not null)
        {
            query[DiaryViewModel.DayQueryKey] = value;
        }

        Assert.False(DiaryViewModel.TryGetDay(query, out _));
    }

    [Fact]
    public async Task ApplyQuery_OpensTheRequestedDayOnTheNextLoad()
    {
        var day = Today.AddDays(-2);
        _pool.Add(day, "Konzert", 19);

        _diary.ApplyQuery(new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2026-12-09" });
        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(day, _diary.Timeline.SelectedDay);
        Assert.Equal("Konzert", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public async Task ApplyQuery_WithAFutureDay_OpensToday()
    {
        _diary.ApplyQuery(new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2027-01-01" });
        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(Today, _diary.Timeline.SelectedDay);
        Assert.True(_diary.Timeline.IsToday);
    }
}
