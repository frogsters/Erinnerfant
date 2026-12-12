using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The periodic worker (issue #22) on a SQLite database in the user's time zone UTC+1: budget across restarts, quiet
/// hours, the same-day cooldown after a dismiss and the priority pipeline.
/// </summary>
public sealed class ProactiveWorkerServiceTests : IAsyncLifetime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");

    private readonly TestDatabase _db = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FixedTimeProvider _time = new(Local(10, 0), Zone);
    private readonly FakeProactiveProducer _reminders = new(ProactiveCardType.ContactReminder, ProactiveProducerPriority.ContactReminders);
    private readonly CardService _cards;

    public ProactiveWorkerServiceTests()
    {
        _cards = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Run_DeliversOneCardAndRecordsIt()
    {
        _reminders.Due("anna", "ben", "clara");

        var result = await Worker().RunAsync();

        Assert.Equal(ProactiveRunOutcome.Completed, result.Outcome);
        Assert.Equal(1, result.DeliveredCount);
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal("anna", card.SourceKey);
        Assert.Equal(card.Id, Assert.Single(_alerts.Announced).Id);
        var delivery = Assert.Single(await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue));
        Assert.Equal(card.Id, delivery.CardId);
        Assert.Equal(ProactiveCardType.ContactReminder, delivery.CardType);
    }

    [Fact]
    public async Task Run_DeliversSeparateCardsHourByHour()
    {
        _reminders.Due("anna", "ben");
        var worker = Worker();

        await worker.RunAsync();
        _time.Now = _time.Now.AddMinutes(45);
        var tooSoon = await worker.RunAsync();
        _time.Now = _time.Now.AddMinutes(15);
        var nextHour = await worker.RunAsync();

        Assert.Equal(ProactiveRunOutcome.BudgetExhausted, tooSoon.Outcome);
        Assert.Equal(1, nextHour.DeliveredCount);
        Assert.Equal(new[] { "anna", "ben" }, (await _cards.GetVisibleCardsAsync()).Select(c => c.SourceKey));
    }

    [Fact]
    public async Task Run_DeliversAtMostTheDailyBudgetOfCards()
    {
        _reminders.Due("1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
        var worker = Worker();

        for (var hour = 9; hour <= 20; hour++)
        {
            _time.Now = Local(hour, 0);
            await worker.RunAsync();
        }

        Assert.Equal(new ProactiveWorkerOptions().MaxPerDay, (await _cards.GetVisibleCardsAsync()).Count);
    }

    [Fact]
    public async Task Budget_SurvivesARestart()
    {
        _reminders.Due("anna", "ben");
        await Worker().RunAsync();

        _time.Now = _time.Now.AddMinutes(30);
        var afterRestart = await Worker().RunAsync();

        Assert.Equal(ProactiveRunOutcome.BudgetExhausted, afterRestart.Outcome);
        Assert.Single(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task DailyBudget_SurvivesARestartAndResetsTheNextLocalDay()
    {
        _reminders.Due("1", "2", "3", "4", "5", "6", "7", "8", "9");
        for (var hour = 9; hour < 9 + new ProactiveWorkerOptions().MaxPerDay; hour++)
        {
            _time.Now = Local(hour, 0);
            await Worker().RunAsync();
        }

        _time.Now = Local(18, 0);
        var sameDay = await Worker().RunAsync();
        _time.Now = Local(8, 30).AddDays(1);
        var nextDay = await Worker().RunAsync();

        Assert.Equal(ProactiveRunOutcome.BudgetExhausted, sameDay.Outcome);
        Assert.Equal(1, nextDay.DeliveredCount);
    }

    [Theory]
    [InlineData(21, 0)]
    [InlineData(23, 45)]
    [InlineData(3, 0)]
    [InlineData(7, 59)]
    public async Task QuietHours_DeliverNothing(int hour, int minute)
    {
        _reminders.Due("anna");
        _time.Now = Local(hour, minute);

        var result = await Worker().RunAsync();

        Assert.Equal(ProactiveRunOutcome.QuietHours, result.Outcome);
        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Empty(_alerts.Announced);
    }

    [Fact]
    public async Task QuietHours_EndAtEight()
    {
        _reminders.Due("anna");
        _time.Now = Local(8, 0);

        Assert.Equal(1, (await Worker().RunAsync()).DeliveredCount);
    }

    [Fact]
    public async Task DismissingACard_SilencesItsCategoryForTheRestOfTheDay()
    {
        _reminders.Due("anna", "ben");
        var appointments = new FakeProactiveProducer(ProactiveCardType.Appointment, ProactiveProducerPriority.Appointments);
        var worker = Worker(appointments);
        await worker.RunAsync();
        await _cards.DismissAsync(Assert.Single(await _cards.GetVisibleCardsAsync()).Id);

        _time.Now = Local(15, 0);
        var later = await worker.RunAsync();
        appointments.Due("arzt");
        _time.Now = Local(17, 0);
        var otherCategory = await worker.RunAsync();
        _time.Now = Local(9, 0).AddDays(1);
        var nextDay = await worker.RunAsync();

        Assert.Equal(0, later.DeliveredCount);
        Assert.Equal(1, otherCategory.DeliveredCount);
        Assert.Equal("arzt", (await _cards.GetVisibleCardsAsync())[0].SourceKey);
        Assert.Equal(1, nextDay.DeliveredCount);
        Assert.Contains(await _cards.GetVisibleCardsAsync(), c => c.SourceKey == "ben");
    }

    [Fact]
    public async Task Producers_AreAskedInPriorityOrderSoAppointmentsWin()
    {
        var movement = new FakeProactiveProducer(ProactiveCardType.Movement, ProactiveProducerPriority.Movement);
        var appointments = new FakeProactiveProducer(ProactiveCardType.Appointment, ProactiveProducerPriority.Appointments);
        movement.Due("walk");
        _reminders.Due("anna");
        appointments.Due("arzt");

        await Worker(movement, appointments).RunAsync();

        Assert.Equal("arzt", Assert.Single(await _cards.GetVisibleCardsAsync()).SourceKey);
    }

    [Fact]
    public async Task AFailingProducer_DoesNotSilenceTheOthers()
    {
        var appointments = new FakeProactiveProducer(ProactiveCardType.Appointment, ProactiveProducerPriority.Appointments) { Failure = new InvalidOperationException("calendar") };
        _reminders.Due("anna");

        var result = await Worker(appointments).RunAsync();

        Assert.Equal(1, result.DeliveredCount);
    }

    [Fact]
    public async Task CardsNoLongerDue_AreRetired()
    {
        _reminders.Due("anna");
        var worker = Worker();
        await worker.RunAsync();
        _reminders.DueKeys.Clear();

        _time.Now = Local(11, 30);
        await worker.RunAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task ACardAlreadyShown_IsNeitherRepeatedNorCountedAgain()
    {
        _reminders.Due("anna");
        var worker = Worker();
        await worker.RunAsync();
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        await _cards.ParkAsync(card.Id);

        _time.Now = Local(12, 0);
        var result = await worker.RunAsync();

        Assert.Equal(0, result.DeliveredCount);
        Assert.Single(await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue));
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task Producers_GetTheRecentDeliveriesAndSettings()
    {
        _reminders.Due("anna");
        _settings.Save(_settings.Current with { MinimumCallSeconds = 30 });
        var worker = Worker();
        await worker.RunAsync();

        _time.Now = Local(12, 0);
        await worker.RunAsync();

        var context = _reminders.Contexts[^1];
        Assert.Equal(new DateOnly(2026, 12, 11), context.Today);
        Assert.Equal(30, context.Settings.MinimumCallSeconds);
        Assert.Equal("anna", Assert.Single(context.RecentDeliveries).SourceKey);
    }

    [Fact]
    public async Task OldDeliveries_ArePurged()
    {
        await _db.ProactiveDeliveries.AddAsync(new ProactiveDelivery { Id = Guid.NewGuid(), DeliveredAtUtc = _time.Now.UtcDateTime.AddDays(-31) });

        await Worker().RunAsync();

        Assert.Empty(await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue));
    }

    [Fact]
    public async Task ConcurrentRuns_DoNotDeliverTwice()
    {
        _reminders.Due("anna", "ben");
        var worker = Worker();

        var results = await Task.WhenAll(worker.RunAsync(), worker.RunAsync(), worker.RunAsync());

        Assert.Equal(1, results.Sum(r => r.DeliveredCount));
    }

    private static DateTimeOffset Local(int hour, int minute) => new(2026, 12, 11, hour, minute, 0, TimeSpan.FromHours(1));

    private ProactiveWorkerService Worker(params IProactiveCardProducer[] others) =>
        new([_reminders, .. others], _cards, _db.ProactiveDeliveries, _settings, new ProactiveWorkerOptions(), _time, NullLogger<ProactiveWorkerService>.Instance);
}
