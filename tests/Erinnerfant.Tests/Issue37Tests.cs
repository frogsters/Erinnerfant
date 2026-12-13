using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The gentle audiovisual impulses of issue #37: check-ins, greeting, visitor invitation, cues and settings.</summary>
public class Issue37Tests
{
    private static readonly ProactiveEngagementOptions Options = new();
    private static readonly DateOnly Day = new(2026, 12, 12);
    private const int PerDay = AppSettings.DefaultCheckInsPerDay;
    private static readonly EngagementSnapshot Nothing = new(GamesAvailable: true, HasOpenGame: false, OpenListTitle: null);

    // --- Quiet hours ---------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(QuietHoursPreset.Standard, 21, 0, 8, 0)]
    [InlineData(QuietHoursPreset.Early, 20, 0, 8, 0)]
    [InlineData(QuietHoursPreset.Late, 22, 0, 7, 30)]
    public void QuietHoursPresets_HaveTheirTimes(QuietHoursPreset preset, int startHour, int startMinute, int endHour, int endMinute)
    {
        var quiet = QuietHours.For(preset);

        Assert.Equal(new TimeOnly(startHour, startMinute), quiet.Start);
        Assert.Equal(new TimeOnly(endHour, endMinute), quiet.End);
    }

    [Theory]
    [InlineData(22, 30, true)]
    [InlineData(2, 0, true)]
    [InlineData(7, 29, true)]
    [InlineData(7, 30, false)]
    [InlineData(21, 59, false)]
    public void LateQuietHours_RunPastMidnight(int hour, int minute, bool expected) =>
        Assert.Equal(expected, QuietHours.For(QuietHoursPreset.Late).Contains(new TimeOnly(hour, minute)));

    // --- Check-in slots ------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(9, 30, CheckInSlot.Morning)]
    [InlineData(15, 0, CheckInSlot.Afternoon)]
    [InlineData(18, 0, CheckInSlot.EarlyEvening)]
    public void DueSlot_FollowsTheWindows(int hour, int minute, CheckInSlot expected)
    {
        var now = Day.ToDateTime(new TimeOnly(hour, minute));

        Assert.Equal(expected, ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [], Options, PerDay));
    }

    [Theory]
    [InlineData(8, 30)]
    [InlineData(14, 0)]
    [InlineData(20, 0)]
    public void OutsideTheWindows_NoCheckInIsDue(int hour, int minute)
    {
        var now = Day.ToDateTime(new TimeOnly(hour, minute));

        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [], Options, PerDay));
    }

    [Fact]
    public void QuietHours_SilenceAWindowThatReachesIntoThem()
    {
        var now = Day.ToDateTime(new TimeOnly(19, 0));
        var quiet = new QuietHours(new TimeOnly(18, 30), new TimeOnly(8, 0));

        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(now, now, quiet, [], Options, PerDay));
    }

    [Fact]
    public void AWindow_IsDeliveredOnlyOncePerDay()
    {
        var now = Day.ToDateTime(new TimeOnly(10, 30));
        var earlier = now.AddHours(-4);

        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [(CheckInSlot.Morning, earlier)], Options, PerDay));
    }

    [Fact]
    public void CheckIns_KeepTheMinimumGap()
    {
        var now = Day.ToDateTime(new TimeOnly(14, 45));

        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [(CheckInSlot.Morning, now.AddMinutes(-60))], Options, PerDay));
        Assert.Equal(
            CheckInSlot.Afternoon,
            ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [(CheckInSlot.Morning, now.AddHours(-2))], Options, PerDay));
    }

    [Fact]
    public void CheckIns_StopAtTheDailyMaximum()
    {
        var now = Day.ToDateTime(new TimeOnly(18, 0));
        Assert.Null(ProactiveEngagementPlanner.GetDueSlot(now, now, QuietHours.Standard, [(CheckInSlot.Morning, now.AddHours(-8))], Options, checkInsPerDay: 1));
    }

    [Fact]
    public void CheckInKeys_RoundTripOnlyForTheSameDay()
    {
        var key = ProactiveEngagementPlanner.CreateCheckInKey(CheckInSlot.Afternoon, Day);

        Assert.Equal(CheckInSlot.Afternoon, ProactiveEngagementPlanner.ParseCheckInSlot(key, Day));
        Assert.Null(ProactiveEngagementPlanner.ParseCheckInSlot(key, Day.AddDays(1)));
        Assert.Null(ProactiveEngagementPlanner.ParseCheckInSlot("contact-reminder:x", Day));
    }

    // --- Activities ----------------------------------------------------------------------------------------------

    [Fact]
    public void Activity_PrefersAnOpenGameThenAnOpenList()
    {
        Assert.Equal(EngagementActivity.ContinueGame, ProactiveEngagementPlanner.ChooseActivity(new(true, true, "Einkauf"), CheckInSlot.Morning, Day));
        Assert.Equal(EngagementActivity.OpenList, ProactiveEngagementPlanner.ChooseActivity(new(true, false, "Einkauf"), CheckInSlot.Morning, Day));
        Assert.Equal(EngagementActivity.OpenList, ProactiveEngagementPlanner.ChooseActivity(new(false, true, "Einkauf"), CheckInSlot.Morning, Day));
    }

    [Fact]
    public void Activity_RotatesCalmlyWithoutAnythingOpen()
    {
        var activities = Enum.GetValues<CheckInSlot>().Select(s => ProactiveEngagementPlanner.ChooseActivity(Nothing, s, Day)).ToHashSet();

        Assert.Equal(3, activities.Count);
        Assert.DoesNotContain(EngagementActivity.PlayGame, Enum.GetValues<CheckInSlot>()
            .Select(s => ProactiveEngagementPlanner.ChooseActivity(Nothing with { GamesAvailable = false }, s, Day)));
    }

    [Fact]
    public void Invitations_OpenTheMatchingPage()
    {
        Assert.Equal(Routes.Games, EngagementTexts.CreateInvitation(EngagementActivity.ContinueGame, Nothing).Route);
        Assert.Equal(Routes.Lists, EngagementTexts.CreateInvitation(EngagementActivity.OpenList, Nothing with { OpenListTitle = "Apotheke" }).Route);
        Assert.Equal(Erinnerfant.Services.Diary.DiaryFilters.CreateLocation(Erinnerfant.Services.Diary.DiaryFilter.Calls), EngagementTexts.CreateInvitation(EngagementActivity.CallSomeone, Nothing).Route);
        Assert.Null(EngagementTexts.CreateInvitation(EngagementActivity.Walk, Nothing).Route);
        Assert.Contains("Apotheke", EngagementTexts.CreateInvitation(EngagementActivity.OpenList, Nothing with { OpenListTitle = "Apotheke" }).Text);
    }

    // --- Check-in producer ---------------------------------------------------------------------------------------

    [Fact]
    public async Task Producer_DeliversOneCalmCheckInPerWindow()
    {
        var producer = Producer(new TimeOnly(9, 30));

        var production = await producer.ProduceAsync(Context(new TimeOnly(9, 30), []));

        var card = Assert.Single(production.Candidates).Card;
        Assert.Equal(ProactiveCardType.CheckIn, card.CardType);
        Assert.Equal(AppResources.CheckInMorningTitle, card.Title);
        Assert.Equal(ProactiveCardAccent.Calm, card.Accent);
        Assert.Equal(ProactiveEngagementPlanner.CreateCheckInKey(CheckInSlot.Morning, Day), card.SourceKey);
        Assert.Contains(card.SourceKey!, production.CurrentSourceKeys);
    }

    [Fact]
    public async Task Producer_KeepsTodaysCheckInsAndDeliversNothingMoreInTheSameWindow()
    {
        var key = ProactiveEngagementPlanner.CreateCheckInKey(CheckInSlot.Morning, Day);
        var delivered = new ProactiveDelivery { CardType = ProactiveCardType.CheckIn, SourceKey = key, DeliveredAtUtc = Day.ToDateTime(new TimeOnly(9, 10), DateTimeKind.Utc) };

        var production = await Producer(new TimeOnly(10, 30)).ProduceAsync(Context(new TimeOnly(10, 30), [delivered]));

        Assert.Empty(production.Candidates);
        Assert.Equal([key], production.CurrentSourceKeys);
    }

    [Fact]
    public async Task Producer_IsSilentWhenCheckInsAreSwitchedOff()
    {
        var context = Context(new TimeOnly(9, 30), []) with { Settings = new AppSettings(DailyCheckIns: false) };

        var production = await Producer(new TimeOnly(9, 30)).ProduceAsync(context);

        Assert.Empty(production.Candidates);
        Assert.Empty(production.CurrentSourceKeys);
    }

    [Fact]
    public void CheckIns_HaveTheLowestPriorityAndMayNotifyInTheBackground()
    {
        Assert.Equal(ProactiveProducerPriority.CheckIns, Enum.GetValues<ProactiveProducerPriority>().Max());
        Assert.True(CardAlertPolicy.AllowsBackgroundNotification(ProactiveCardType.CheckIn));
        Assert.Equal(8, (int)ProactiveCardType.CheckIn);
    }

    // --- Greeting on app open ------------------------------------------------------------------------------------

    [Fact]
    public void Greeting_IsDueAfterAPauseOnly()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        var noon = new TimeOnly(10, 0);

        Assert.True(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.Chime, now, noon, null, null, QuietHours.Standard, Options));
        Assert.True(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.Chime, now, noon, now.AddMinutes(-50), now.AddHours(-3), QuietHours.Standard, Options));
        Assert.False(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.Chime, now, noon, now.AddMinutes(-2), null, QuietHours.Standard, Options));
        Assert.False(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.Chime, now, noon, now.AddMinutes(-50), now.AddMinutes(-60), QuietHours.Standard, Options));
        Assert.False(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.Off, now, noon, null, null, QuietHours.Standard, Options));
        Assert.False(ProactiveEngagementPlanner.IsGreetingDue(AppOpenGreeting.ChimeAndVoice, now, new TimeOnly(22, 0), null, null, QuietHours.Standard, Options));
    }

    [Fact]
    public async Task Service_GreetsOnceAndNotOnAQuickTabSwitch()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings(AppOpenGreeting: AppOpenGreeting.ChimeAndVoice));
        var state = new FakeEngagementStateStore();
        var service = Service(settings, state, time);

        var first = await service.TryClaimGreetingAsync();
        time.Now = time.Now.AddMinutes(5);
        var quickSwitch = await service.TryClaimGreetingAsync();

        Assert.NotNull(first);
        Assert.True(first.Speak);
        Assert.StartsWith("Schön, dass du da bist.", first.SpokenText);
        Assert.Null(quickSwitch);
        Assert.Equal(time.Now, state.LastSeenUtc);
    }

    [Fact]
    public async Task Service_StaysSilentInTheQuietHours()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 12, 23, 0, 0, TimeSpan.Zero));
        var state = new FakeEngagementStateStore();

        Assert.Null(await Service(new FakeSettingsService(), state, time).TryClaimGreetingAsync());
        Assert.Null(state.LastGreetingUtc);
    }

    [Fact]
    public async Task ViewModel_GreetsWithChimeAndSpeaksOnlyWhenChosen()
    {
        var engagement = new FakeEngagementService
        {
            Greeting = new AppOpenGreetingCue(new EngagementInvitation(EngagementActivity.Walk, "Spaziergang?", null), Speak: false, "Hallo")
        };
        var cues = new FakeGentleCueService();
        var speech = new FakeTextToSpeechService();
        var viewModel = EngagementViewModel(engagement, cues, speech, new FakeNavigation());

        Assert.True(await viewModel.GreetAsync());
        Assert.Equal([true], cues.Calls);
        Assert.Empty(speech.Spoken);

        engagement.Greeting = engagement.Greeting with { Speak = true };
        await viewModel.GreetAsync();
        Assert.Equal(["Hallo"], speech.Spoken);

        engagement.Greeting = null;
        Assert.False(await viewModel.GreetAsync());
    }

    [Fact]
    public async Task ViewModel_LeavingRecordsTheVisitAndStopsTheCues()
    {
        var engagement = new FakeEngagementService();
        var viewModel = EngagementViewModel(engagement, new FakeGentleCueService(), new FakeTextToSpeechService(), new FakeNavigation());
        viewModel.UpdateCues(cuesEnabled: true, hasOpenGame: true, hasOpenLists: true, hasNotices: true);

        viewModel.Deactivate();

        Assert.Equal(1, engagement.SeenCount);
        Assert.False(viewModel.PulseOpenGame || viewModel.PulseOpenLists || viewModel.PulseNotices);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task AcceptingAnInvitation_OpensItsPageWithAGentleTap()
    {
        var cues = new FakeGentleCueService();
        var navigation = new FakeNavigation();
        var viewModel = EngagementViewModel(new FakeEngagementService(), cues, new FakeTextToSpeechService(), navigation);

        await viewModel.AcceptAsync(new EngagementInvitation(EngagementActivity.ContinueGame, "Weiter?", Routes.Games));

        Assert.Equal([Routes.Games], navigation.Visited);
        Assert.Equal([false], cues.Calls);
    }

    // --- Visual cues ---------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(false, ContrastMode.Normal, false, true)]
    [InlineData(true, ContrastMode.Normal, false, false)]
    [InlineData(false, ContrastMode.High, false, false)]
    [InlineData(false, ContrastMode.Normal, true, false)]
    public void AttentionCues_NeedAnimationsNormalViewAndNormalContrast(bool simpleView, ContrastMode contrast, bool reducedMotion, bool expected)
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(Contrast: contrast, SimpleView: simpleView),
            SystemAccessibilityState.Default with { AreAnimationsReduced = reducedMotion });

        Assert.Equal(expected, appearance.ShowAttentionCues);
    }

    [Fact]
    public void Pulses_FollowTheGateAndWhatIsWaiting()
    {
        var viewModel = EngagementViewModel(new FakeEngagementService(), new FakeGentleCueService(), new FakeTextToSpeechService(), new FakeNavigation());

        viewModel.UpdateCues(cuesEnabled: true, hasOpenGame: true, hasOpenLists: false, hasNotices: true);
        Assert.True(viewModel.PulseOpenGame);
        Assert.False(viewModel.PulseOpenLists);
        Assert.True(viewModel.PulseNotices);

        viewModel.UpdateCues(cuesEnabled: false, hasOpenGame: true, hasOpenLists: true, hasNotices: true);
        Assert.False(viewModel.PulseOpenGame || viewModel.PulseOpenLists || viewModel.PulseNotices);
    }

    // --- Visitor invitation --------------------------------------------------------------------------------------

    [Fact]
    public void WithoutCalls_NoVisitorComesWhateverTheMood()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

        Assert.Empty(SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Sad), TamagotchiScene.Meadow, now, isDemoMode: false));
        Assert.Empty(SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Happy), TamagotchiScene.Meadow, now, isDemoMode: false));
    }

    [Fact]
    public async Task Tamagotchi_ShowsTheVisitorsInvitationOnlyBesideTheElephant()
    {
        var viewModel = new DashboardTamagotchiViewModel(new StatusTamagotchiService(Status(TamagotchiMood.Sad)), NullLogger<DashboardTamagotchiViewModel>.Instance);
        viewModel.UpdateLayout(DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal), SystemAccessibilityState.Default), DashboardHeaderMode.Expanded);
        await viewModel.LoadCommand.ExecuteAsync(null);
        EngagementInvitation? accepted = null;
        viewModel.InvitationAccepted += (_, i) => accepted = i;

        viewModel.SetInvitation(new EngagementInvitation(EngagementActivity.ContinueGame, "Weiterspielen?", Routes.Games));

        Assert.True(viewModel.ShowInvitation);

        // Visitors come only with calls (issue #91); without one the elephant itself asks.
        Assert.Empty(viewModel.Visitors);
        Assert.EndsWith("fragt: Weiterspielen?", viewModel.InvitationText);
        viewModel.AcceptInvitationCommand.Execute(null);
        Assert.Equal(Routes.Games, accepted?.Route);

        viewModel.UpdateLayout(DashboardAppearance.Resolve(new AppSettings(SimpleView: true), SystemAccessibilityState.Default), DashboardHeaderMode.Expanded);
        Assert.False(viewModel.ShowInvitation);
    }

    // --- Sound and haptics ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData(true, true, 1, 1)]
    [InlineData(false, true, 0, 1)]
    [InlineData(true, false, 1, 0)]
    public async Task GentleCue_FollowsTheHapticsSettingAndTheSoundRequest(bool haptics, bool withSound, int expectedTaps, int expectedChimes)
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings(GentleHaptics: haptics));
        var tones = new FakeTonePlayer();
        var taps = new FakeHaptics();

        await new GentleCueService(tones, taps, settings, NullLogger<GentleCueService>.Instance).PlayAsync(withSound);

        Assert.Equal(expectedTaps, taps.Count);
        Assert.Equal(expectedChimes, tones.Chimes);
    }

    [Fact]
    public async Task ForegroundCheckIn_PlaysTheGentleCueInsteadOfTheTrumpet()
    {
        var alerts = new FakeCardAlertService();
        var cues = new FakeGentleCueService();
        var coordinator = new CardAlertCoordinator(alerts, new FakeSettingsService(), TimeProvider.System, NullLogger<CardAlertCoordinator>.Instance, cues);

        await coordinator.AnnounceAsync(new ProactiveCard { Id = Guid.NewGuid(), CardType = ProactiveCardType.CheckIn });
        await coordinator.AnnounceAsync(new ProactiveCard { Id = Guid.NewGuid(), CardType = ProactiveCardType.ContactReminder });

        Assert.Equal([true], cues.Calls);
        Assert.Equal(1, alerts.ToneCount);
    }

    [Fact]
    public async Task MutedCardTones_SilenceTheForegroundCheckInToo()
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings(MuteCardTones: true));
        var cues = new FakeGentleCueService();
        var coordinator = new CardAlertCoordinator(new FakeCardAlertService(), settings, TimeProvider.System, NullLogger<CardAlertCoordinator>.Instance, cues);

        await coordinator.AnnounceAsync(new ProactiveCard { Id = Guid.NewGuid(), CardType = ProactiveCardType.CheckIn });

        Assert.Empty(cues.Calls);
    }

    // --- Settings ------------------------------------------------------------------------------------------------

    [Fact]
    public void Defaults_AreCalm()
    {
        var defaults = new AppSettings();

        Assert.True(defaults.DailyCheckIns);
        Assert.Equal(4, defaults.CheckInsPerDay);
        Assert.Equal(AppOpenGreeting.Chime, defaults.AppOpenGreeting);
        Assert.True(defaults.GentleHaptics);
        Assert.Equal(QuietHoursPreset.Standard, defaults.QuietHours);
    }

    [Fact]
    public void Settings_RoundTripThroughStorage()
    {
        var settings = new AppSettings(DailyCheckIns: false, AppOpenGreeting: AppOpenGreeting.ChimeAndVoice, GentleHaptics: false, QuietHours: QuietHoursPreset.Late);
        var stored = AppSettingsStorage.ToStoredValues(settings);

        var read = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal(settings, read);
    }

    [Fact]
    public void SettingsPage_OffersTheImpulsesWithSegmentedRowsForThreeOptions()
    {
        var settings = new FakeSettingsService();
        var viewModel = new ProactiveSettingsViewModel(settings, new FakeNavigation(), new ProactiveWorkerOptions(), new FakeAdminSession(), NullLogger<ProactiveSettingsViewModel>.Instance);
        var groups = viewModel.EngagementGroups;

        Assert.Equal(
            [AppResources.CheckInsTitle, AppResources.CheckInsPerDayTitle, AppResources.AppOpenGreetingTitle, AppResources.GentleHapticsTitle, AppResources.QuietHoursTitle, AppResources.MorningRoutineSettingTitle, AppResources.MorningRoutineTimeTitle],
            groups.Select(g => g.Title));
        Assert.True(groups[1].UsesSegmentedRow);
        Assert.True(groups[2].UsesSegmentedRow);
        Assert.True(groups[4].UsesSegmentedRow);
        Assert.False(groups[0].UsesSegmentedRow);

        groups[0].Options.Single(o => o.Value.Equals(false)).SelectCommand.Execute(null);
        groups[2].Options.Single(o => o.Value.Equals(AppOpenGreeting.ChimeAndVoice)).SelectCommand.Execute(null);
        groups[3].Options.Single(o => o.Value.Equals(false)).SelectCommand.Execute(null);
        groups[4].Options.Single(o => o.Value.Equals(QuietHoursPreset.Late)).SelectCommand.Execute(null);

        Assert.Equal(new AppSettings(DailyCheckIns: false, AppOpenGreeting: AppOpenGreeting.ChimeAndVoice, GentleHaptics: false, QuietHours: QuietHoursPreset.Late), settings.Current);
        Assert.Contains("22:00", viewModel.RulesText);
        Assert.Contains("07:30", viewModel.RulesText);
    }

    [Fact]
    public void Markup_BindsTheImpulses()
    {
        var main = Markup("Views", "MainPage.xaml");
        var settingsPage = Markup("Views", "ProactiveSettingsPage.xaml");

        Assert.Contains("controls:AttentionPulse.IsActive=\"{Binding Engagement.PulseOpenGame}\"", main);
        Assert.Contains("controls:AttentionPulse.IsActive=\"{Binding Engagement.PulseOpenLists}\"", main);
        Assert.Contains("controls:AttentionPulse.IsActive=\"{Binding Engagement.PulseNotices}\"", main);
        Assert.DoesNotContain("Tamagotchi.AcceptInvitationCommand", main);
        Assert.DoesNotContain("Tamagotchi.ShowInvitation", main);
        Assert.Contains("BindableLayout.ItemsSource=\"{Binding EngagementGroups}\"", settingsPage);
        Assert.Contains("<themes:SettingsSizes />", settingsPage);
    }

    private static string Markup(string folder, string file) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", folder, file));

    private static TamagotchiStatus Status(TamagotchiMood mood) => TamagotchiMoodCalculator.Calculate(
        new TamagotchiActivity(0, 0, 0, 0),
        new HashSet<TamagotchiCategory> { TamagotchiCategory.Calls, TamagotchiCategory.Places, TamagotchiCategory.Games },
        new TamagotchiOptions(),
        allowGrumpyMood: true) with
    { Mood = mood };

    private static CheckInCardProducer Producer(TimeOnly localTime)
    {
        var time = new FixedTimeProvider(new DateTimeOffset(Day.ToDateTime(localTime), TimeSpan.Zero));
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), time, NullLogger<CardService>.Instance);
        return new CheckInCardProducer(new FakeEngagementService(), cards, Options, time);
    }

    private static ProactiveContext Context(TimeOnly localTime, IReadOnlyList<ProactiveDelivery> deliveries) =>
        new(Day.ToDateTime(localTime, DateTimeKind.Utc), Day, deliveries, new AppSettings());

    // Games and lists are switched off, so the service never reads them.
    private static ProactiveEngagementService Service(FakeSettingsService settings, FakeEngagementStateStore state, TimeProvider time) => new(
        null!,
        null!,
        new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), time, NullLogger<CardService>.Instance),
        new FakeDataPoolService(),
        Features(),
        settings,
        state,
        Options,
        time,
        NullLogger<ProactiveEngagementService>.Instance);

    private static FakeFeatureFlagService Features()
    {
        var features = new FakeFeatureFlagService();
        features.Disabled.Add(FeatureNames.Games);
        features.Disabled.Add(FeatureNames.Lists);
        return features;
    }

    private static DashboardEngagementViewModel EngagementViewModel(
        IProactiveEngagementService engagement,
        IGentleCueService cues,
        FakeTextToSpeechService speech,
        FakeNavigation navigation) =>
        new(engagement, cues, speech, navigation, NullLogger<DashboardEngagementViewModel>.Instance);

    private sealed class StatusTamagotchiService(TamagotchiStatus status) : ITamagotchiService
    {
        public Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Task.FromResult(status);
    }
}

internal sealed class FakeEngagementStateStore : IEngagementStateStore
{
    public DateTimeOffset? LastSeenUtc { get; set; }

    public DateTimeOffset? LastGreetingUtc { get; set; }
}

internal sealed class FakeEngagementService : IProactiveEngagementService
{
    public EngagementSnapshot Snapshot { get; set; } = new(true, false, null);

    public AppOpenGreetingCue? Greeting { get; set; }

    public EngagementInvitation? Invitation { get; set; }

    public int SeenCount { get; private set; }

    public Task<EngagementSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) => Task.FromResult(Snapshot);

    public Task<AppOpenGreetingCue?> TryClaimGreetingAsync(CancellationToken cancellationToken = default) => Task.FromResult(Greeting);

    public Task<EngagementInvitation?> GetInvitationAsync(CancellationToken cancellationToken = default) => Task.FromResult(Invitation);

    public void MarkSeen() => SeenCount++;
}

internal sealed class FakeGentleCueService : IGentleCueService
{
    public List<bool> Calls { get; } = new();

    public Task<bool> PlayAsync(bool withSound, CancellationToken cancellationToken = default)
    {
        Calls.Add(withSound);
        return Task.FromResult(true);
    }
}

internal sealed class FakeHaptics : IGentleHapticsService
{
    public int Count { get; private set; }

    public void PerformGentleTap() => Count++;
}

internal sealed class FakeTonePlayer : IAppTonePlayer
{
    public int Chimes { get; private set; }

    public Task<AppTonePlayResult> PlayStartToneAsync(CancellationToken cancellationToken = default) => Task.FromResult(AppTonePlayResult.Played);

    public Task<AppTonePlayResult> PlaySoftChimeAsync(CancellationToken cancellationToken = default)
    {
        Chimes++;
        return Task.FromResult(AppTonePlayResult.Played);
    }

    public Task<AppTonePlayResult> PlaySadToneAsync(CancellationToken cancellationToken = default) => Task.FromResult(AppTonePlayResult.Played);
}
