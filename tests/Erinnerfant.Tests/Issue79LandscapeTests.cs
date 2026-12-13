using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The landscape follows the elephant's mood (issue #79).</summary>
public class Issue79LandscapeTests
{
    private readonly DemoMoodOverride _override = new(NullLogger<DemoMoodOverride>.Instance);

    [Theory]
    [InlineData(TamagotchiMood.Happy, TamagotchiScene.Meadow)]
    [InlineData(TamagotchiMood.Sad, TamagotchiScene.Desert)]
    [InlineData(TamagotchiMood.Angry, TamagotchiScene.Desert)]
    public void Landscape_IsAMeadowWhenHappyAndADesertOtherwise(TamagotchiMood mood, TamagotchiScene expected)
    {
        Assert.Equal(expected, TamagotchiLandscape.For(mood));
    }

    [Fact]
    public void Landscape_CoversEveryMood()
    {
        foreach (var mood in Enum.GetValues<TamagotchiMood>())
        {
            Assert.True(Enum.IsDefined(TamagotchiLandscape.For(mood)));
        }
    }

    [Theory]
    [InlineData(TamagotchiMood.Happy, TamagotchiScene.Meadow)]
    [InlineData(TamagotchiMood.Sad, TamagotchiScene.Desert)]
    [InlineData(TamagotchiMood.Angry, TamagotchiScene.Desert)]
    public async Task Tamagotchi_ShowsTheLandscapeOfTheRealMood(TamagotchiMood mood, TamagotchiScene expected)
    {
        var viewModel = await LoadedAsync(mood);

        Assert.Equal(expected, viewModel.Scene);
    }

    [Fact]
    public async Task Tamagotchi_ChangesTheLandscapeWithTheDemoMoodAndBackWithTheReset()
    {
        var viewModel = await LoadedAsync(TamagotchiMood.Happy);
        Assert.Equal(TamagotchiScene.Meadow, viewModel.Scene);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _override.Set(TamagotchiMood.Sad);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiScene.Desert, viewModel.Scene);
        Assert.Contains(nameof(DashboardTamagotchiViewModel.Scene), changed);

        _override.Set(TamagotchiMood.Happy);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiScene.Meadow, viewModel.Scene);

        _override.Set(TamagotchiMood.Angry);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiScene.Desert, viewModel.Scene);

        _override.Reset();
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiScene.Meadow, viewModel.Scene);
    }

    [Fact]
    public async Task Tamagotchi_WithARealSadMood_StaysInTheDesertAfterADemoResetToo()
    {
        var viewModel = await LoadedAsync(TamagotchiMood.Sad);
        _override.Set(TamagotchiMood.Happy);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(TamagotchiScene.Meadow, viewModel.Scene);

        _override.Reset();
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TamagotchiScene.Desert, viewModel.Scene);
    }

    [Fact]
    public async Task Tamagotchi_WithoutAStatusYetShowsTheMeadow()
    {
        var viewModel = new DashboardTamagotchiViewModel(new StatusService(null), NullLogger<DashboardTamagotchiViewModel>.Instance);

        Assert.Equal(TamagotchiScene.Meadow, viewModel.Scene);
        await Task.CompletedTask;
    }

    [Theory]
    [InlineData(true, ContrastMode.Normal, false)]
    [InlineData(false, ContrastMode.Normal, true)]
    [InlineData(false, ContrastMode.High, false)]
    public void Scene_IsOnlyDrawnWithDecorations(bool simpleView, ContrastMode contrast, bool expected)
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(SimpleView: simpleView, Contrast: contrast, ShowTamagotchi: true), SystemAccessibilityState.Default);

        Assert.Equal(expected, DashboardHeaderLayout.Resolve(appearance, DashboardHeaderMode.Expanded).ShowScene);
    }

    [Fact]
    public void DemoPreview_FollowsTheChosenMoodAndTheReset()
    {
        var viewModel = new DemoSettingsViewModel(
            new FakeSettingsService(), new NoopNotifications(), _override, new FakeAdminSession(), NullLogger<DemoSettingsViewModel>.Instance);
        Assert.False(viewModel.HasMoodOverride);

        viewModel.MoodGroup.Options.Single(o => Equals(o.Value, TamagotchiMood.Sad)).SelectCommand.Execute(null);
        Assert.Equal(TamagotchiScene.Desert, viewModel.PreviewScene);

        viewModel.MoodGroup.Options.Single(o => Equals(o.Value, TamagotchiMood.Happy)).SelectCommand.Execute(null);
        Assert.Equal(TamagotchiScene.Meadow, viewModel.PreviewScene);

        viewModel.MoodGroup.Options.Single(o => Equals(o.Value, TamagotchiMood.Angry)).SelectCommand.Execute(null);
        Assert.Equal(TamagotchiScene.Desert, viewModel.PreviewScene);

        viewModel.MoodGroup.Options[0].SelectCommand.Execute(null);
        Assert.False(viewModel.HasMoodOverride);
    }

    [Fact]
    public void Markup_BindsTheBackdropToTheMoodOnTheStartPageAndInThePreview()
    {
        var main = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views", "MainPage.xaml"));
        var demo = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views", "DemoSettingsPage.xaml"));

        Assert.Contains("Scene=\"{Binding Tamagotchi.Scene}\"", main);
        Assert.Contains("Mood=\"{Binding Tamagotchi.Mood}\"", main);
        Assert.Contains("Scene=\"{Binding PreviewScene}\"", demo);
        Assert.Contains("Mood=\"{Binding PreviewMood}\"", demo);
        Assert.Contains("{DynamicResource DashboardDesert}", demo);
    }

    private async Task<DashboardTamagotchiViewModel> LoadedAsync(TamagotchiMood mood)
    {
        var viewModel = new DashboardTamagotchiViewModel(
            new StatusService(Status(mood)), NullLogger<DashboardTamagotchiViewModel>.Instance, moodOverride: _override);
        viewModel.UpdateLayout(
            DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal), SystemAccessibilityState.Default), DashboardHeaderMode.Expanded);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    private static TamagotchiStatus Status(TamagotchiMood mood) => TamagotchiMoodCalculator.Calculate(
        new TamagotchiActivity(2, 1, 0, 0),
        new HashSet<TamagotchiCategory> { TamagotchiCategory.Calls, TamagotchiCategory.Places, TamagotchiCategory.Games },
        new TamagotchiOptions(),
        allowGrumpyMood: true) with
    { Mood = mood };

    private sealed class StatusService(TamagotchiStatus? status) : ITamagotchiService
    {
        public Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(status ?? throw new InvalidOperationException("no status"));
    }

    private sealed class NoopNotifications : IDemoNotificationService
    {
        public Task<DemoNotificationOutcome> TriggerAsync(DemoNotificationKind kind, TimeSpan delay) => Task.FromResult(DemoNotificationOutcome.Shown);

        public Task ShowAsync(DemoNotificationKind kind) => Task.CompletedTask;
    }
}
