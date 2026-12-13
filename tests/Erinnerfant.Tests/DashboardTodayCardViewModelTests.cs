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

public sealed class DashboardTodayCardViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeNavigation _navigation = new();
    private readonly DashboardTodayCardViewModel _card;

    public DashboardTodayCardViewModelTests()
    {
        _card = CreateCard(_navigation, new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Load_SummarizesTodayOnlyAndReadsNoOtherDay()
    {
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10));
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today.AddDays(-1), "Friseur", 9));

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.True(_card.IsAvailable);
        Assert.Equal("Termin „Arzt“ um 10:00 Uhr.", _card.SummaryText);
        Assert.DoesNotContain("Friseur", _card.SummaryText, StringComparison.Ordinal);
        Assert.Equal(DataPoolRange.ForDay(Today), Assert.Single(_pool.Ranges));
    }

    [Fact]
    public async Task Load_OnAnEmptyToday_ShowsTheWarmMessage()
    {
        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiarySummaryEmptyToday, _card.SummaryText);
    }

    [Fact]
    public async Task Load_FollowsTheDateAcrossMidnight()
    {
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today.AddDays(1), "Zahnarzt", 8));
        var tomorrow = CreateCard(_navigation, new DateTimeOffset(2026, 12, 13, 15, 0, 0, TimeSpan.Zero));

        await tomorrow.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Termin „Zahnarzt“ um 08:00 Uhr.", tomorrow.SummaryText);
    }

    [Fact]
    public async Task AnIncompleteEmptyRead_NeverClaimsThatNothingHappened()
    {
        _pool.FailedSources = [DataPoolSourceKind.Call];

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiaryIncompleteHint, _card.SummaryText);
    }

    [Fact]
    public async Task AnIncompleteReadWithEntries_StillSummarizesThem()
    {
        _pool.FailedSources = [DataPoolSourceKind.Call];
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10));

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Termin „Arzt“ um 10:00 Uhr.", _card.SummaryText);
    }

    [Fact]
    public async Task UnreadableToday_LeavesAnEmptySummaryAndKeepsTheButtons()
    {
        _pool.Failure = new InvalidOperationException("database");

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, _card.SummaryText);
        Assert.True(_card.IsNoteAvailable);
        Assert.True(_card.IsDiaryAvailable);
        Assert.False(_card.HasError);
    }

    [Fact]
    public async Task BothFeaturesOff_HideThePanelAndReadNothing()
    {
        _features.Disabled.Add(FeatureNames.DailyLog);
        _features.Disabled.Add(FeatureNames.Diary);

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.False(_card.IsAvailable);
        Assert.Empty(_pool.Ranges);
    }

    [Fact]
    public void EachButton_FollowsItsOwnFeature()
    {
        _features.Disabled.Add(FeatureNames.Diary);
        _card.RefreshAvailability();

        Assert.True(_card.IsAvailable);
        Assert.True(_card.IsNoteAvailable);
        Assert.False(_card.IsDiaryAvailable);

        _features.Disabled.Remove(FeatureNames.Diary);
        _features.Disabled.Add(FeatureNames.DailyLog);
        _card.RefreshAvailability();

        Assert.True(_card.IsAvailable);
        Assert.False(_card.IsNoteAvailable);
        Assert.True(_card.IsDiaryAvailable);
    }

    [Fact]
    public void RefreshAvailability_NotifiesThePanelVisibility()
    {
        var changed = new List<string?>();
        _features.Disabled.Add(FeatureNames.DailyLog);
        _features.Disabled.Add(FeatureNames.Diary);
        _card.RefreshAvailability();
        _card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _features.Disabled.Clear();
        _card.RefreshAvailability();

        Assert.Contains(nameof(DashboardTodayCardViewModel.IsAvailable), changed);
    }

    [Fact]
    public async Task OpenNote_GoesToTheLogEventPage()
    {
        await _card.OpenNoteCommand.ExecuteAsync(null);

        Assert.Equal(Routes.LogEvent, Assert.Single(_navigation.Visited));
        Assert.False(_card.HasError);
    }

    [Fact]
    public async Task OpenDiary_GoesToTheDiaryOnToday()
    {
        await _card.OpenDiaryCommand.ExecuteAsync(null);

        Assert.Equal(DiaryViewModel.CreateLocation(Today), Assert.Single(_navigation.Visited));
        Assert.False(_card.HasError);
    }

    [Fact]
    public async Task TheButtons_ShowAFriendlyErrorWhenNavigationFails()
    {
        var card = CreateCard(new ThrowingNavigation(), DateTimeOffset.UnixEpoch);

        await card.OpenNoteCommand.ExecuteAsync(null);
        Assert.Equal(AppResources.ErrorGeneric, card.ErrorMessage);

        await card.OpenDiaryCommand.ExecuteAsync(null);
        Assert.True(card.HasError);
    }

    [Fact]
    public void TheLabels_AreShortGermanWordsWithClearDescriptions()
    {
        Assert.Equal("Notiz", AppResources.TodayPanelNoteButton);
        Assert.Equal("Tagebuch", AppResources.TodayPanelDiaryButton);
        Assert.False(string.IsNullOrWhiteSpace(AppResources.TodayPanelNoteDescription));
        Assert.False(string.IsNullOrWhiteSpace(AppResources.TodayPanelDiaryDescription));
    }

    private DashboardTodayCardViewModel CreateCard(INavigationService navigation, DateTimeOffset now) =>
        new(_pool, new DiarySummaryBuilder(), _features, navigation, new FixedTimeProvider(now), NullLogger<DashboardTodayCardViewModel>.Instance);

    private sealed class ThrowingNavigation : INavigationService
    {
        public Task GoToAsync(string route) => throw new InvalidOperationException("route");

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => throw new InvalidOperationException("route");

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => throw new InvalidOperationException("route");

        public Task GoBackAsync() => throw new InvalidOperationException("route");
    }
}
