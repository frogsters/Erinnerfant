using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Gamification;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class DashboardTamagotchiTests
{
    private static readonly SystemAccessibilityState Default = SystemAccessibilityState.Default;

    [Fact]
    public void StandardView_ShowsTheSceneAndMovesTheWeatherBesideTheClock()
    {
        var layout = Resolve(new AppSettings(Contrast: ContrastMode.Normal), DashboardHeaderMode.Expanded);

        Assert.Equal(new DashboardHeaderLayout(ShowScene: true, ShowMascot: true, WeatherBesideClock: true), layout);
    }

    [Theory]
    [InlineData(true, ContrastMode.Normal, false, true)]
    [InlineData(false, ContrastMode.High, false, true)]
    [InlineData(false, ContrastMode.System, true, true)]
    [InlineData(false, ContrastMode.Normal, false, false)]
    public void SimpleViewHighContrastOrDisabled_FallBackToThePlainHeader(bool simpleView, ContrastMode contrast, bool systemHighContrast, bool showTamagotchi)
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(Contrast: contrast, SimpleView: simpleView, ShowTamagotchi: showTamagotchi),
            Default with { IsHighContrastEnabled = systemHighContrast });

        Assert.False(appearance.ShowTamagotchi);
        Assert.Equal(DashboardHeaderLayout.Plain, DashboardHeaderLayout.Resolve(appearance, DashboardHeaderMode.Expanded));
    }

    [Theory]
    [InlineData(DashboardHeaderMode.Collapsed)]
    [InlineData(DashboardHeaderMode.NoticeBar)]
    public void CollapsedHeader_HidesTheElephant(DashboardHeaderMode mode)
    {
        var layout = Resolve(new AppSettings(Contrast: ContrastMode.Normal), mode);

        Assert.True(layout.ShowScene);
        Assert.False(layout.ShowMascot);
    }

    [Fact]
    public void Appearance_CarriesTheChosenLandscape()
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal, TamagotchiScene: TamagotchiScene.Desert), Default);

        Assert.Equal(TamagotchiScene.Desert, appearance.TamagotchiScene);
    }

    [Fact]
    public async Task ViewModel_LoadsTheMoodAndShowsTheElephantOnlyWhileExpanded()
    {
        var service = new FakeTamagotchiService(TamagotchiMood.Sad);
        var viewModel = CreateViewModel(service);
        viewModel.UpdateLayout(Appearance(), DashboardHeaderMode.Expanded);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.ShowMascot);
        Assert.True(viewModel.WeatherBesideClock);
        Assert.False(viewModel.WeatherAtRight);
        Assert.Equal(TamagotchiMood.Sad, viewModel.Mood);
        Assert.Equal(AppResources.TamagotchiStatusSad, viewModel.StatusText);
        Assert.Contains(AppResources.TamagotchiMoodSad, viewModel.AccessibleText);

        viewModel.UpdateLayout(Appearance(), DashboardHeaderMode.Collapsed);

        Assert.False(viewModel.ShowMascot);
        Assert.True(viewModel.ShowScene);
    }

    [Fact]
    public async Task ViewModel_ReadsNothingWhileTheElephantIsHidden()
    {
        var service = new FakeTamagotchiService(TamagotchiMood.Happy);
        var viewModel = CreateViewModel(service);
        viewModel.UpdateLayout(Appearance(showTamagotchi: false), DashboardHeaderMode.Expanded);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(0, service.Calls);
        Assert.False(viewModel.ShowMascot);
        Assert.True(viewModel.WeatherAtRight);
    }

    [Fact]
    public async Task ViewModel_KeepsTheLastMoodWhenReadingFails()
    {
        var service = new FakeTamagotchiService(TamagotchiMood.Happy);
        var viewModel = CreateViewModel(service);
        viewModel.UpdateLayout(Appearance(), DashboardHeaderMode.Expanded);
        await viewModel.LoadCommand.ExecuteAsync(null);

        service.Failure = new InvalidOperationException("broken");
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TamagotchiMood.Happy, viewModel.Mood);
        Assert.False(viewModel.HasError);
    }

    [Fact]
    public async Task FeedOverview_ListsTheFourActivitiesAndClosesWhenTheElephantDisappears()
    {
        var viewModel = CreateViewModel(new FakeTamagotchiService(TamagotchiMood.Angry));
        viewModel.UpdateLayout(Appearance(), DashboardHeaderMode.Expanded);
        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.ToggleFeedCommand.Execute(null);

        Assert.True(viewModel.IsFeedOpen);
        Assert.Equal(
            [AppResources.TamagotchiCategoryCalls, AppResources.TamagotchiCategoryPlaces, AppResources.TamagotchiCategoryDiary, AppResources.TamagotchiCategoryGames],
            viewModel.FeedItems.Select(i => i.Title));
        Assert.Equal("1 von 2 Telefonaten", viewModel.FeedItems[0].ValueText);
        Assert.Equal("12 von 20 Minuten", viewModel.FeedItems[3].ValueText);
        Assert.Equal(AppResources.TamagotchiCategoryOff, viewModel.FeedItems[2].ValueText);
        Assert.Equal("Das hat den Erinnerfant in den letzten 48 Stunden gefüttert:", viewModel.FeedIntro);

        viewModel.UpdateLayout(Appearance(simpleView: true), DashboardHeaderMode.Expanded);

        Assert.False(viewModel.IsFeedOpen);
    }

    [Fact]
    public void FeedOverview_DoesNotOpenWithoutAMood()
    {
        var viewModel = CreateViewModel(new FakeTamagotchiService(TamagotchiMood.Happy));

        viewModel.ToggleFeedCommand.Execute(null);

        Assert.False(viewModel.IsFeedOpen);
    }

    private static DashboardHeaderLayout Resolve(AppSettings settings, DashboardHeaderMode mode) =>
        DashboardHeaderLayout.Resolve(DashboardAppearance.Resolve(settings, Default), mode);

    private static DashboardAppearance Appearance(bool showTamagotchi = true, bool simpleView = false) =>
        DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal, ShowTamagotchi: showTamagotchi, SimpleView: simpleView), Default);

    private static DashboardTamagotchiViewModel CreateViewModel(ITamagotchiService service) =>
        new(service, NullLogger<DashboardTamagotchiViewModel>.Instance);

    private sealed class FakeTamagotchiService(TamagotchiMood mood) : ITamagotchiService
    {
        public int Calls { get; private set; }

        public Exception? Failure { get; set; }

        public Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Failure is not null)
            {
                return Task.FromException<TamagotchiStatus>(Failure);
            }

            HashSet<TamagotchiCategory> available = [TamagotchiCategory.Calls, TamagotchiCategory.Places, TamagotchiCategory.Games];
            var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(1, 0, 0, 12.4), available, new TamagotchiOptions(), allowGrumpyMood: true);
            return Task.FromResult(status with { Mood = mood });
        }
    }
}
