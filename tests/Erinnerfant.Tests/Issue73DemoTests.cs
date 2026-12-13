using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Demo area of the admin settings (issue #73).</summary>
public class Issue73DemoTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeCardAlertService _alerts = new();
    private readonly RecordingScheduler _scheduler = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeAdminSession _admin = new();
    private readonly RecordingTonePlayer _tones = new();
    private readonly DemoMoodOverride _mood = new(NullLogger<DemoMoodOverride>.Instance);

    [Theory]
    [InlineData(DemoNotificationKind.Reminder, ProactiveCardType.Demo)]
    [InlineData(DemoNotificationKind.GentleImpulse, ProactiveCardType.CheckIn)]
    public void Create_BuildsClearlyMarkedDemoContentForTheRealChannel(DemoNotificationKind kind, ProactiveCardType type)
    {
        var card = DemoNotifications.Create(kind, Now.UtcDateTime);

        Assert.Equal(type, card.CardType);
        Assert.StartsWith("Demo:", card.Title);
        Assert.StartsWith(DemoNotifications.SourceKeyPrefix, card.SourceKey);
        Assert.NotEqual(Guid.Empty, card.Id);
        Assert.False(string.IsNullOrWhiteSpace(card.ShortText));
        Assert.Equal(Now.UtcDateTime, card.CreatedAtUtc);
    }

    [Fact]
    public void Delays_OfferRightAwayFiveAndFifteenSeconds()
    {
        Assert.Equal([TimeSpan.Zero, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)], DemoNotifications.Delays);
    }

    [Fact]
    public async Task Trigger_WithoutDelay_ShowsTheNotificationRightAway()
    {
        var service = Service(_scheduler);

        var outcome = await service.TriggerAsync(DemoNotificationKind.Reminder, TimeSpan.Zero);

        Assert.Equal(DemoNotificationOutcome.Shown, outcome);
        Assert.Equal(ProactiveCardType.Demo, Assert.Single(_alerts.Notifications).CardType);
        Assert.Empty(_scheduler.Scheduled);
    }

    [Fact]
    public async Task Trigger_WithDelay_HandsItToThePlatformScheduler()
    {
        var service = Service(_scheduler);

        var outcome = await service.TriggerAsync(DemoNotificationKind.GentleImpulse, TimeSpan.FromSeconds(15));

        Assert.Equal(DemoNotificationOutcome.Scheduled, outcome);
        Assert.Equal((DemoNotificationKind.GentleImpulse, TimeSpan.FromSeconds(15)), Assert.Single(_scheduler.Scheduled));
        Assert.Empty(_alerts.Notifications);
    }

    [Fact]
    public async Task Trigger_WithDelayAndNoScheduler_ShowsItInTheAppAfterTheDelay()
    {
        var clock = new ManualTimeProvider(Now);
        var service = new DemoNotificationService(_alerts, NullLogger<DemoNotificationService>.Instance, timeProvider: clock);

        await service.TriggerAsync(DemoNotificationKind.Reminder, TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromSeconds(4));
        Assert.Empty(_alerts.Notifications);

        clock.Advance(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 100 && _alerts.Notifications.Count == 0; i++)
        {
            await Task.Delay(10);
        }

        Assert.Single(_alerts.Notifications);
    }

    [Fact]
    public void NotificationService_HasNoAccessToCardsOrStatistics()
    {
        var parameters = typeof(DemoNotificationService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();

        Assert.DoesNotContain(typeof(ICardService), parameters);
        Assert.DoesNotContain(typeof(ICardRepository), parameters);
    }

    [Fact]
    public void MoodOverride_ReplacesOnlyTheShownMoodAndResetsToTheRealOne()
    {
        var real = Status(TamagotchiMood.Happy);
        var changes = 0;
        _mood.Changed += (_, _) => changes++;

        _mood.Set(TamagotchiMood.Sad);
        _mood.Set(TamagotchiMood.Sad);
        var shown = _mood.Apply(real);

        Assert.Equal(TamagotchiMood.Sad, shown.Mood);
        Assert.Equal(real.Activity, shown.Activity);
        Assert.Equal(real.FulfillmentRatio, shown.FulfillmentRatio);
        Assert.Equal(TamagotchiMood.Happy, real.Mood);
        Assert.Equal(1, changes);

        _mood.Reset();

        Assert.False(_mood.IsActive);
        Assert.Same(real, _mood.Apply(real));
        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task Tamagotchi_ShowsTheDemoMoodAndTheRealOneAfterTheReset()
    {
        var tamagotchi = new CountingTamagotchiService(Status(TamagotchiMood.Happy));
        var viewModel = new DashboardTamagotchiViewModel(tamagotchi, NullLogger<DashboardTamagotchiViewModel>.Instance, moodOverride: _mood);
        viewModel.UpdateLayout(DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal), SystemAccessibilityState.Default), DashboardHeaderMode.Expanded);

        _mood.Set(TamagotchiMood.Sad);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiMood.Sad, viewModel.Mood);
        Assert.Equal(TamagotchiMood.Happy, tamagotchi.Status.Mood);

        _mood.Reset();
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiMood.Happy, viewModel.Mood);
    }

    [Fact]
    public void ViewModel_SwitchesTheDemoModeLikeBefore()
    {
        var viewModel = ViewModel();

        viewModel.DemoGroup.Options.Single(o => (bool)o.Value).SelectCommand.Execute(null);

        Assert.True(_settings.Current.DemoMode);
        Assert.True(viewModel.DemoGroup.UsesVerticalList);
    }

    [Fact]
    public void ViewModel_RefusesTheDemoModeWhileTheAdminTierIsLocked()
    {
        var viewModel = ViewModel();
        _admin.IsAdminUnlocked = false;

        viewModel.DemoGroup.Options.Single(o => (bool)o.Value).SelectCommand.Execute(null);

        Assert.False(_settings.Current.DemoMode);
    }

    [Fact]
    public async Task ViewModel_SendsRightAwayByDefault()
    {
        var viewModel = ViewModel();

        await viewModel.SendReminderCommand.ExecuteAsync(null);

        Assert.Single(_alerts.Notifications);
        Assert.Equal(AppResourcesText.DemoNotificationShown, viewModel.NotificationStatusText);
        Assert.True(viewModel.HasNotificationStatus);
    }

    [Fact]
    public async Task ViewModel_SchedulesWithTheChosenDelay()
    {
        var viewModel = ViewModel();
        Assert.True(viewModel.DelayGroup.UsesSegmentedRow);
        Assert.Equal(["Sofort", "5 s", "15 s"], viewModel.DelayGroup.Options.Select(o => o.ShortTitle));

        viewModel.DelayGroup.Options[2].SelectCommand.Execute(null);
        await viewModel.SendGentleImpulseCommand.ExecuteAsync(null);

        Assert.Equal(TimeSpan.FromSeconds(15), viewModel.Delay);
        Assert.Equal((DemoNotificationKind.GentleImpulse, TimeSpan.FromSeconds(15)), Assert.Single(_scheduler.Scheduled));
        Assert.Contains("15", viewModel.NotificationStatusText);
        Assert.Empty(_alerts.Notifications);
    }

    [Fact]
    public async Task ViewModel_SendsNothingWhileTheAdminTierIsLocked()
    {
        var viewModel = ViewModel();
        _admin.IsAdminUnlocked = false;

        await viewModel.SendReminderCommand.ExecuteAsync(null);

        Assert.Empty(_alerts.Notifications);
    }

    [Fact]
    public async Task ViewModel_PlaysTheRealSounds()
    {
        var viewModel = ViewModel();

        await viewModel.PlayTrumpetCommand.ExecuteAsync(null);
        await viewModel.PlayChimeCommand.ExecuteAsync(null);
        await viewModel.PlaySadToneCommand.ExecuteAsync(null);

        Assert.Equal(["trumpet", "chime", "sad"], _tones.Played);
        Assert.Equal(AppResourcesText.DemoSoundPlayed, viewModel.SoundStatusText);
    }

    [Fact]
    public async Task ViewModel_WithoutTonePlayer_ReportsThatSoundsAreUnsupported()
    {
        var viewModel = new DemoSettingsViewModel(_settings, Service(_scheduler), _mood, _admin, NullLogger<DemoSettingsViewModel>.Instance);

        await viewModel.PlayTrumpetCommand.ExecuteAsync(null);

        Assert.Equal(AppResourcesText.DemoSoundUnsupported, viewModel.SoundStatusText);
    }

    [Fact]
    public void ViewModel_SetsTheSadMoodWithItsSoundAndResetsToRealOperation()
    {
        var viewModel = ViewModel();
        Assert.False(viewModel.HasMoodOverride);
        Assert.Equal(DemoSettingsViewModel.RealMood, viewModel.MoodGroup.Options[0].Value);

        viewModel.MoodGroup.Options.Single(o => Equals(o.Value, TamagotchiMood.Sad)).SelectCommand.Execute(null);

        Assert.Equal(TamagotchiMood.Sad, _mood.Mood);
        Assert.True(viewModel.HasMoodOverride);
        Assert.Equal(TamagotchiMood.Sad, viewModel.PreviewMood);
        Assert.Contains("Traurig", viewModel.MoodStatusText);
        Assert.Equal(["sad"], _tones.Played);

        viewModel.MoodGroup.Options[0].SelectCommand.Execute(null);

        Assert.Null(_mood.Mood);
        Assert.False(viewModel.HasMoodOverride);
        Assert.Equal(AppResourcesText.DemoMoodInactive, viewModel.MoodStatusText);
    }

    [Fact]
    public void ViewModel_ShowsAnActiveDemoMoodWhenOpenedAgain()
    {
        _mood.Set(TamagotchiMood.Angry);

        var viewModel = ViewModel();

        Assert.True(viewModel.HasMoodOverride);
        Assert.True(viewModel.MoodGroup.Options.Single(o => Equals(o.Value, TamagotchiMood.Angry)).IsSelected);
    }

    [Fact]
    public void DemoArea_IsAnAdminRoute()
    {
        Assert.True(AdminRoutes.Contains(Routes.DemoSettings));
    }

    [Fact]
    public void ProactivePage_NoLongerHoldsTheDemoSwitchOrTheToneTest()
    {
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views", "ProactiveSettingsPage.xaml"));

        Assert.DoesNotContain("DemoGroup", markup);
        Assert.DoesNotContain("TestToneCommand", markup);
    }

    [Fact]
    public void Page_UsesSettingsSizesThemeColorsAndLocalizedTexts()
    {
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views", "DemoSettingsPage.xaml"));
        var root = XDocument.Parse(markup).Root!;

        Assert.Contains("<themes:SettingsSizes />", markup);
        Assert.DoesNotContain(root.Descendants().Attributes(), a => a.Value.StartsWith('#'));
        foreach (var button in root.Descendants().Where(e => e.Name.LocalName == "Button"))
        {
            Assert.Matches("PrimaryButton|SecondaryButton", (string?)button.Attribute("Style"));
            Assert.StartsWith("{x:Static strings:AppResources.", (string?)button.Attribute("Text"));
            Assert.StartsWith("{Binding ", (string?)button.Attribute("Command"));
        }

        foreach (var section in new[] { "NotificationSection", "SoundSection", "MoodSection" })
        {
            Assert.Contains(root.Descendants(), e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == section);
        }
    }

    private DemoNotificationService Service(IDemoNotificationScheduler? scheduler) =>
        new(_alerts, NullLogger<DemoNotificationService>.Instance, scheduler, new FixedTimeProvider(Now));

    private DemoSettingsViewModel ViewModel() =>
        new(_settings, Service(_scheduler), _mood, _admin, NullLogger<DemoSettingsViewModel>.Instance, _tones);

    private static TamagotchiStatus Status(TamagotchiMood mood) => TamagotchiMoodCalculator.Calculate(
        new TamagotchiActivity(2, 1, 0, 0),
        new HashSet<TamagotchiCategory> { TamagotchiCategory.Calls, TamagotchiCategory.Places, TamagotchiCategory.Games },
        new TamagotchiOptions(),
        allowGrumpyMood: true) with
    { Mood = mood };

    private static class AppResourcesText
    {
        public static string DemoNotificationShown => Resources.Strings.AppResources.DemoNotificationShown;

        public static string DemoSoundPlayed => Resources.Strings.AppResources.DemoSoundPlayed;

        public static string DemoSoundUnsupported => Resources.Strings.AppResources.DemoSoundUnsupported;

        public static string DemoMoodInactive => Resources.Strings.AppResources.DemoMoodInactive;
    }

    private sealed class RecordingScheduler : IDemoNotificationScheduler
    {
        public List<(DemoNotificationKind Kind, TimeSpan Delay)> Scheduled { get; } = new();

        public void Schedule(DemoNotificationKind kind, TimeSpan delay) => Scheduled.Add((kind, delay));
    }

    private sealed class RecordingTonePlayer : IAppTonePlayer
    {
        public List<string> Played { get; } = new();

        public Task<AppTonePlayResult> PlayStartToneAsync(CancellationToken cancellationToken = default) => Play("trumpet");

        public Task<AppTonePlayResult> PlaySoftChimeAsync(CancellationToken cancellationToken = default) => Play("chime");

        public Task<AppTonePlayResult> PlaySadToneAsync(CancellationToken cancellationToken = default) => Play("sad");

        private Task<AppTonePlayResult> Play(string tone)
        {
            Played.Add(tone);
            return Task.FromResult(AppTonePlayResult.Played);
        }
    }

    private sealed class CountingTamagotchiService(TamagotchiStatus status) : ITamagotchiService
    {
        public TamagotchiStatus Status => status;

        public Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default) => Task.FromResult(status);
    }
}
