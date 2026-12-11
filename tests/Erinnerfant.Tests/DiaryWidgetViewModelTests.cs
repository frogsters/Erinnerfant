using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

public sealed class DiaryWidgetViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly DiaryWidgetViewModel _widget;

    public DiaryWidgetViewModelTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
        _widget = new DiaryWidgetViewModel(_pool, new DiarySummaryBuilder(), _features, _navigation, _dialogs, time, NullLogger<DiaryWidgetViewModel>.Instance);
    }

    [Fact]
    public async Task Load_SummarizesTodayInOneSentence()
    {
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10));
        _pool.Add(Create(DataPoolSourceKind.Call, Today, "Anna", 16, direction: CallDirection.Incoming));

        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.True(_widget.IsAvailable);
        Assert.True(_widget.IsLoaded);
        Assert.Equal(Today, _widget.SelectedDay);
        Assert.Equal(AppResources.DiaryToday, _widget.DayHeadline);
        Assert.Equal("Termin „Arzt“ um 10:00 Uhr und Anruf von Anna.", _widget.SummaryText);
        Assert.Equal(DataPoolRange.ForDay(Today), Assert.Single(_pool.Ranges));
        Assert.Contains(_widget.SummaryText, _widget.AccessibleText, StringComparison.Ordinal);
        Assert.False(_widget.NextDayCommand.CanExecute(null));
    }

    [Fact]
    public async Task Load_OnAnEmptyToday_ShowsTheWarmMessage()
    {
        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiarySummaryEmptyToday, _widget.SummaryText);
    }

    [Fact]
    public async Task DisabledDiary_HidesTheWidgetAndReadsNothing()
    {
        _features.Disabled.Add(FeatureNames.Diary);

        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.False(_widget.IsAvailable);
        Assert.False(_widget.IsLoaded);
        Assert.Empty(_pool.Ranges);
    }

    [Fact]
    public void RefreshAvailability_FollowsTheFeatureFlag()
    {
        Assert.True(_widget.IsAvailable);

        _features.Disabled.Add(FeatureNames.Diary);
        _widget.RefreshAvailability();
        Assert.False(_widget.IsAvailable);

        _features.Disabled.Remove(FeatureNames.Diary);
        _widget.RefreshAvailability();
        Assert.True(_widget.IsAvailable);
    }

    [Fact]
    public async Task Swiping_BrowsesDayByDayButNeverIntoTheFuture()
    {
        _pool.Add(Today.AddDays(-1), "Kuchen gebacken", 15);
        await _widget.LoadCommand.ExecuteAsync(null);

        await _widget.PreviousDayCommand.ExecuteAsync(null);

        Assert.Equal(Today.AddDays(-1), _widget.SelectedDay);
        Assert.Equal(AppResources.DiaryYesterday, _widget.DayHeadline);
        Assert.Equal("„Kuchen gebacken“.", _widget.SummaryText);
        Assert.True(_widget.NextDayCommand.CanExecute(null));

        await _widget.NextDayCommand.ExecuteAsync(null);

        Assert.Equal(Today, _widget.SelectedDay);
        Assert.False(_widget.NextDayCommand.CanExecute(null));
    }

    [Fact]
    public async Task PastDayWithoutEntries_GetsTheCalmMessageOfPastDays()
    {
        await _widget.PreviousDayCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiarySummaryEmptyDay, _widget.SummaryText);
    }

    [Fact]
    public async Task Load_KeepsABrowsedDay()
    {
        await _widget.PreviousDayCommand.ExecuteAsync(null);
        await _widget.PreviousDayCommand.ExecuteAsync(null);

        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.Equal(Today.AddDays(-2), _widget.SelectedDay);
    }

    [Fact]
    public async Task Tap_OpensTheDiaryPageOnTheShownDay()
    {
        await _widget.PreviousDayCommand.ExecuteAsync(null);

        await _widget.OpenDiaryCommand.ExecuteAsync(null);

        Assert.Equal($"{Routes.Diary}?day=2026-12-10", Assert.Single(_navigation.Visited));
        Assert.True(FeatureRoutes.IsAvailable($"//{_navigation.Visited[0]}", _features));
    }

    [Fact]
    public async Task FailingPool_ShowsAnErrorInsideTheWidget()
    {
        _pool.Failure = new InvalidOperationException("broken");

        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ErrorGeneric, _widget.ErrorMessage);
        Assert.False(_widget.IsLoaded);
    }

    [Fact]
    public async Task IncompleteSources_AreHinted()
    {
        _pool.FailedSources = [DataPoolSourceKind.Appointment];

        await _widget.LoadCommand.ExecuteAsync(null);

        Assert.True(_widget.IsIncomplete);
    }

    [Fact]
    public async Task StaleLoads_NeverOverwriteTheLatestDay()
    {
        var slowLoad = new TaskCompletionSource();
        _pool.Gate = slowLoad.Task;
        _pool.Add(Today.AddDays(-1), "Gestern", 10);
        _pool.Add(Today, "Heute", 10);

        var stale = _widget.LoadCommand.ExecuteAsync(null);
        _pool.Gate = null;
        await _widget.PreviousDayCommand.ExecuteAsync(null);
        slowLoad.SetResult();
        await stale;

        Assert.Equal(Today.AddDays(-1), _widget.SelectedDay);
        Assert.Equal("„Gestern“.", _widget.SummaryText);
    }

    [Fact]
    public async Task SecondaryActions_OnToday_OfferOpeningAndLogging()
    {
        await _widget.ShowActionsCommand.ExecuteAsync(null);

        Assert.Equal(new[] { AppResources.DiaryWidgetActionOpen, AppResources.DiaryWidgetActionLog }, _dialogs.LastOptions);
        Assert.Empty(_navigation.Visited);
    }

    [Fact]
    public async Task SecondaryActions_OnAPastDay_OfferTheWayBackToToday()
    {
        await _widget.PreviousDayCommand.ExecuteAsync(null);
        _dialogs.Choice = AppResources.DiaryWidgetActionToday;

        await _widget.ShowActionsCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiaryWidgetActionToday, _dialogs.LastOptions[0]);
        Assert.Equal(Today, _widget.SelectedDay);
    }

    [Fact]
    public async Task SecondaryActions_WithoutDailyLog_LeaveOutLogging()
    {
        _features.Disabled.Add(FeatureNames.DailyLog);
        _dialogs.Choice = AppResources.DiaryWidgetActionOpen;

        await _widget.ShowActionsCommand.ExecuteAsync(null);

        Assert.DoesNotContain(AppResources.DiaryWidgetActionLog, _dialogs.LastOptions);
        Assert.Equal(DiaryViewModel.CreateLocation(Today), Assert.Single(_navigation.Visited));
    }

    [Fact]
    public async Task SecondaryActions_LogOpensTheLogPage()
    {
        _dialogs.Choice = AppResources.DiaryWidgetActionLog;

        await _widget.ShowActionsCommand.ExecuteAsync(null);

        Assert.Equal(Routes.LogEvent, Assert.Single(_navigation.Visited));
    }
}
