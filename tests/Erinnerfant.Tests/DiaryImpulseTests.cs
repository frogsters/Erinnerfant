using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

/// <summary>The diary messages and the configurable number of check-ins of issue #53.</summary>
public sealed class DiaryImpulseTests
{
    private static readonly ProactiveEngagementOptions Options = new();
    private static readonly DateOnly Day = new(2026, 12, 12);
    private static readonly EngagementSnapshot Quiet = new(GamesAvailable: false, HasOpenGame: false, OpenListTitle: null);

    // --- Diary messages -----------------------------------------------------------------------------------------

    [Fact]
    public void AGapOfThreeDays_IsNamedInTheDiarySlot()
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 3 };

        Assert.Equal(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Fact]
    public void AGapOfTwoDays_ReceivesTheGentleRecommendationInstead()
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 2 };

        Assert.Equal(EngagementActivity.WriteDiary, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Fact]
    public void WithoutAnyKnownEntry_TheRecommendationIsGentleAndNamesNoDays()
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = null };

        Assert.Equal(EngagementActivity.WriteDiary, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Fact]
    public void ADayWithANote_NeedsNoDiaryMessage()
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 0 };

        Assert.NotEqual(EngagementActivity.WriteDiary, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
        Assert.NotEqual(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Theory]
    [InlineData(CheckInSlot.Morning)]
    [InlineData(CheckInSlot.Noon)]
    [InlineData(CheckInSlot.Afternoon)]
    [InlineData(CheckInSlot.Evening)]
    public void TheDiaryMessages_AppearOnlyOnceADay(CheckInSlot slot)
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 5 };

        var activity = ProactiveEngagementPlanner.ChooseActivity(snapshot, slot, Day);

        Assert.NotEqual(EngagementActivity.DiaryGap, activity);
        Assert.NotEqual(EngagementActivity.WriteDiary, activity);
    }

    [Fact]
    public void WithOneCheckInPerDay_TheDiaryMessageMovesToTheAfternoon()
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 5 };

        Assert.Equal(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.Afternoon, Day, checkInsPerDay: 1));
        Assert.NotEqual(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day, checkInsPerDay: 1));
    }

    [Fact]
    public void WithoutTheDailyLog_NoDiaryMessageIsOffered()
    {
        var snapshot = Quiet with { DiaryAvailable = false, DaysWithoutDiaryEntry = 9 };

        Assert.NotEqual(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Fact]
    public void AGameLeftInTheMiddle_StillComesFirst()
    {
        var snapshot = new EngagementSnapshot(true, true, null, DiaryAvailable: true, DaysWithoutDiaryEntry: 9);

        Assert.Equal(EngagementActivity.ContinueGame, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
    }

    [Fact]
    public void ADiaryGap_ComesBeforeAnOpenListInTheDiarySlotOnly()
    {
        var snapshot = Quiet with { OpenListTitle = "Einkauf", DiaryAvailable = true, DaysWithoutDiaryEntry = 4 };

        Assert.Equal(EngagementActivity.DiaryGap, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.EarlyEvening, Day));
        Assert.Equal(EngagementActivity.OpenList, ProactiveEngagementPlanner.ChooseActivity(snapshot, CheckInSlot.Morning, Day));
    }

    [Fact]
    public void TheGentleRecommendation_IsWarmAndNeverAMust()
    {
        var invitation = EngagementTexts.CreateInvitation(EngagementActivity.WriteDiary, Quiet);

        Assert.Equal(AppResources.EngagementWriteDiary, invitation.Text);
        Assert.Contains("tut gut", invitation.Text, StringComparison.Ordinal);
        Assert.Contains("vielleicht", invitation.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("muss", invitation.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Routes.LogEvent, invitation.Route);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(12)]
    public void TheGapMessage_NamesTheActualNumberOfDays(int days)
    {
        var snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = days };

        var invitation = EngagementTexts.CreateInvitation(EngagementActivity.DiaryGap, snapshot);

        Assert.Contains($"seit {days} Tagen nichts ins Tagebuch eingetragen", invitation.Text, StringComparison.Ordinal);
        Assert.Equal(Routes.LogEvent, invitation.Route);
        Assert.Equal(EngagementTexts.GetGlyph(EngagementActivity.DiaryGap), EngagementTexts.GetGlyph(EngagementActivity.WriteDiary));
    }

    [Fact]
    public void TheGapMessage_WithoutADayCount_FallsBackToTheGentleRecommendation() =>
        Assert.Equal(AppResources.EngagementWriteDiary, EngagementTexts.CreateInvitation(EngagementActivity.DiaryGap, Quiet).Text);

    [Fact]
    public async Task Snapshot_NamesTheDaysSinceTheLastPersonalNote()
    {
        var pool = new FakeDataPoolService();
        pool.Add(Create(DataPoolSourceKind.Event, Day.AddDays(-5), "Spaziergang", 10) with { EventSource = EventSource.Manual });
        pool.Add(Create(DataPoolSourceKind.Appointment, Day, "Arzt", 10));

        var snapshot = await Service(pool, new FakeFeatureFlagService()).GetSnapshotAsync();

        Assert.True(snapshot.DiaryAvailable);
        Assert.Equal(5, snapshot.DaysWithoutDiaryEntry);
        Assert.Equal(new DataPoolRange(Day.AddDays(-30), Day), Assert.Single(pool.Ranges));
    }

    [Fact]
    public async Task Snapshot_NeverClaimsAGapFromAnIncompleteReadOrWithoutTheDailyLog()
    {
        var pool = new FakeDataPoolService { FailedSources = [DataPoolSourceKind.Event] };
        Assert.Null((await Service(pool, new FakeFeatureFlagService()).GetSnapshotAsync()).DaysWithoutDiaryEntry);

        pool = new FakeDataPoolService { Failure = new InvalidOperationException("database") };
        Assert.Null((await Service(pool, new FakeFeatureFlagService()).GetSnapshotAsync()).DaysWithoutDiaryEntry);

        var features = new FakeFeatureFlagService();
        features.Disabled.Add(FeatureNames.DailyLog);
        pool = new FakeDataPoolService();
        var snapshot = await Service(pool, features).GetSnapshotAsync();

        Assert.False(snapshot.DiaryAvailable);
        Assert.Null(snapshot.DaysWithoutDiaryEntry);
        Assert.Empty(pool.Ranges);
    }

    [Fact]
    public async Task Producer_DeliversTheGapMessageAsTheEveningCheckIn()
    {
        var engagement = new FakeEngagementService { Snapshot = Quiet with { DiaryAvailable = true, DaysWithoutDiaryEntry = 6 } };
        var producer = new CheckInCardProducer(engagement, NoCards(), Options, Time(18, 0));

        var production = await producer.ProduceAsync(Context(18, 0, new AppSettings()));

        var card = Assert.Single(production.Candidates).Card;
        Assert.Contains("seit 6 Tagen", card.DetailText, StringComparison.Ordinal);
        Assert.Equal(Routes.LogEvent, card.PrimaryActionPayload);
    }

    // --- Number of check-ins ------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1, new[] { CheckInSlot.Afternoon })]
    [InlineData(2, new[] { CheckInSlot.Morning, CheckInSlot.EarlyEvening })]
    [InlineData(3, new[] { CheckInSlot.Morning, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening })]
    [InlineData(4, new[] { CheckInSlot.Morning, CheckInSlot.Noon, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening })]
    [InlineData(5, new[] { CheckInSlot.Morning, CheckInSlot.Noon, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening, CheckInSlot.Evening })]
    public void TheCount_SelectsTheWindows(int count, CheckInSlot[] expected) =>
        Assert.Equal(expected, ProactiveEngagementPlanner.GetActiveSlots(count));

    [Theory]
    [InlineData(-3, 1)]
    [InlineData(0, 1)]
    [InlineData(9, 5)]
    public void ACountOutsideTheRange_IsClamped(int count, int expectedSlots) =>
        Assert.Equal(expectedSlots, ProactiveEngagementPlanner.GetActiveSlots(count).Count);

    [Theory]
    [InlineData(12, 0, 4, CheckInSlot.Noon)]
    [InlineData(12, 0, 3, null)]
    [InlineData(20, 0, 5, CheckInSlot.Evening)]
    [InlineData(20, 0, 4, null)]
    [InlineData(9, 30, 1, null)]
    [InlineData(15, 0, 1, CheckInSlot.Afternoon)]
    public void OnlyTheChosenWindows_AreDue(int hour, int minute, int count, CheckInSlot? expected)
    {
        var now = Day.ToDateTime(new TimeOnly(hour, minute));

        Assert.Equal(expected, ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [], Options, count));
    }

    [Fact]
    public void ADayOfFiveCheckIns_RunsThroughAllWindowsAndStops()
    {
        var delivered = new List<(CheckInSlot Slot, DateTime DeliveredAtUtc)>();
        foreach (var (hour, minute) in new[] { (9, 30), (12, 0), (15, 0), (18, 0), (20, 0) })
        {
            var now = Day.ToDateTime(new TimeOnly(hour, minute));
            var slot = ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, delivered, Options, 5);
            Assert.NotNull(slot);
            delivered.Add((slot.Value, now));
        }

        Assert.Equal(5, delivered.Select(d => d.Slot).Distinct().Count());
        var later = Day.ToDateTime(new TimeOnly(20, 20));
        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(later, later, QuietHours.Standard, delivered, Options, 5));
    }

    [Fact]
    public void TheWindows_StayApartAndBeforeTheLatestQuietHoursStart()
    {
        var ordered = Options.Windows.OrderBy(w => w.Start).ToList();

        for (var i = 1; i < ordered.Count; i++)
        {
            Assert.True(ordered[i].Start >= ordered[i - 1].End, $"{ordered[i - 1].Slot} overlaps {ordered[i].Slot}");
        }

        Assert.All(ordered, w => Assert.True(w.End <= new TimeOnly(21, 0)));
        Assert.Equal(AppSettings.MaxCheckInsPerDay, ordered.Count);
        Assert.Equal(TimeSpan.FromMinutes(90), Options.MinimumCheckInGap);
    }

    [Fact]
    public async Task Producer_HonorsTheChosenCount()
    {
        var producer = new CheckInCardProducer(new FakeEngagementService(), NoCards(), Options, Time(20, 0));

        var five = await producer.ProduceAsync(Context(20, 0, new AppSettings(CheckInsPerDay: 5)));
        var four = await producer.ProduceAsync(Context(20, 0, new AppSettings(CheckInsPerDay: 4)));

        Assert.Equal(AppResources.CheckInLateEveningTitle, Assert.Single(five.Candidates).Card.Title);
        Assert.Empty(four.Candidates);
    }

    [Fact]
    public void TheDefault_ProvidesMoreCheckInsThanBefore()
    {
        Assert.Equal(4, new AppSettings().CheckInsPerDay);
        Assert.Equal(1, AppSettings.MinCheckInsPerDay);
        Assert.Equal(5, AppSettings.MaxCheckInsPerDay);
        Assert.True(new ProactiveWorkerOptions().MaxPerDay >= AppSettings.MaxCheckInsPerDay);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void OnlyOneToFiveCheckIns_AreValid(int count, bool expected) =>
        Assert.Equal(expected, AppSettings.IsValidCheckInsPerDay(count));

    [Fact]
    public void TheCount_RoundTripsThroughStorageAndFallsBackWhenInvalid()
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(CheckInsPerDay: 2));
        Assert.Equal(2, AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance).CheckInsPerDay);

        var invalid = new Dictionary<string, string>(stored) { [AppSettingsStorage.CheckInsPerDayKey] = "17" };
        Assert.Equal(4, AppSettingsStorage.FromStoredValues(key => invalid.GetValueOrDefault(key), NullLogger.Instance).CheckInsPerDay);

        Assert.Equal(4, AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance).CheckInsPerDay);
    }

    [Fact]
    public void TheSettingsPage_OffersTheCountNextToTheCheckInSwitch()
    {
        var settings = new FakeSettingsService();
        var viewModel = new ProactiveSettingsViewModel(settings, new FakeNavigation(), new ProactiveWorkerOptions(), new FakeAdminSession(), NullLogger<ProactiveSettingsViewModel>.Instance);
        var group = viewModel.EngagementGroups[1];

        Assert.Equal(AppResources.CheckInsPerDayTitle, group.Title);
        Assert.True(group.UsesSegmentedRow);
        Assert.Equal([1, 2, 3, 4, 5], group.Options.Select(o => (int)o.Value));
        Assert.Equal("3 pro Tag", group.Options.Single(o => o.Value.Equals(3)).Title);

        group.Options.Single(o => o.Value.Equals(2)).SelectCommand.Execute(null);

        Assert.Equal(2, settings.Current.CheckInsPerDay);
    }

    private static CardService NoCards() =>
        new(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), Time(18, 0), NullLogger<CardService>.Instance);

    private static FixedTimeProvider Time(int hour, int minute) =>
        new(new DateTimeOffset(Day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero));

    private static ProactiveContext Context(int hour, int minute, AppSettings settings) =>
        new(Day.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Utc), Day, [], settings);

    private static ProactiveEngagementService Service(FakeDataPoolService pool, FakeFeatureFlagService features)
    {
        features.Disabled.Add(FeatureNames.Games);
        features.Disabled.Add(FeatureNames.Lists);
        var time = Time(18, 0);
        return new ProactiveEngagementService(
            null!,
            null!,
            new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), time, NullLogger<CardService>.Instance),
            pool,
            features,
            new FakeSettingsService(),
            new FakeEngagementStateStore(),
            Options,
            time,
            NullLogger<ProactiveEngagementService>.Instance);
    }
}
