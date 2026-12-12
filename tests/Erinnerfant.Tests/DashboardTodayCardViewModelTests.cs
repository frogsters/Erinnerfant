using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.DataPool;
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
    private readonly TodayPromptProvider _prompts = new();
    private readonly DashboardTodayCardViewModel _card;

    public DashboardTodayCardViewModelTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero));
        _card = new DashboardTodayCardViewModel(_pool, _features, _navigation, _prompts, time, NullLogger<DashboardTodayCardViewModel>.Instance);
    }

    [Fact]
    public async Task EmptyToday_AsksWarmlyAndOffersTheQuestionButton()
    {
        await _card.LoadCommand.ExecuteAsync(null);

        Assert.True(_card.IsAvailable);
        Assert.Equal(TodayCardState.Empty, _card.State);
        Assert.Equal(_prompts.GetPrompt(TodayCardState.Empty, Today), _card.PromptText);
        Assert.False(string.IsNullOrWhiteSpace(_card.PromptText));
        Assert.True(_card.IsInviting);
        Assert.False(_card.HasNote);
        Assert.Equal(AppResources.MainLogEventButton, _card.ActionText);
        Assert.Equal(AppResources.TodayCardNoteDescription, _card.ActionDescription);
        Assert.Equal(DataPoolRange.ForDay(Today), Assert.Single(_pool.Ranges));
    }

    [Fact]
    public async Task AppointmentsWithoutANote_InviteShortlyToANote()
    {
        _pool.Add(Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10));

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.NoNote, _card.State);
        Assert.Equal(_prompts.GetPrompt(TodayCardState.NoNote, Today), _card.PromptText);
        Assert.True(_card.IsInviting);
        Assert.Equal(AppResources.MainLogEventButton, _card.ActionText);
    }

    [Fact]
    public async Task APersonalNote_OnlyOffersToAddMore()
    {
        _pool.Add(Create(DataPoolSourceKind.Event, Today, "Blumen gegossen", 9) with { EventSource = EventSource.Manual });

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.HasNote, _card.State);
        Assert.Equal(string.Empty, _card.PromptText);
        Assert.False(_card.IsInviting);
        Assert.True(_card.HasNote);
        Assert.Equal(AppResources.TodayCardAddMoreButton, _card.ActionText);
        Assert.Equal(AppResources.TodayCardAddMoreDescription, _card.ActionDescription);
    }

    [Fact]
    public async Task Load_FollowsAChangedStateAndNotifiesTheDependentProperties()
    {
        await _card.LoadCommand.ExecuteAsync(null);
        var changed = new List<string?>();
        _card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _pool.Add(Create(DataPoolSourceKind.Event, Today, "Spaziergang", 9) with { EventSource = EventSource.Voice });
        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.HasNote, _card.State);
        Assert.Contains(nameof(DashboardTodayCardViewModel.ActionText), changed);
        Assert.Contains(nameof(DashboardTodayCardViewModel.HasNote), changed);
        Assert.Contains(nameof(DashboardTodayCardViewModel.IsInviting), changed);
    }

    [Fact]
    public async Task TheNextDay_ShowsAnotherQuestion()
    {
        var tomorrow = new DashboardTodayCardViewModel(
            _pool, _features, _navigation, _prompts, new FixedTimeProvider(new DateTimeOffset(2026, 12, 13, 15, 0, 0, TimeSpan.Zero)), NullLogger<DashboardTodayCardViewModel>.Instance);

        await _card.LoadCommand.ExecuteAsync(null);
        await tomorrow.LoadCommand.ExecuteAsync(null);

        Assert.NotEqual(_card.PromptText, tomorrow.PromptText);
    }

    [Fact]
    public async Task UnreadableToday_FallsBackToTheNeutralInvitationAndKeepsTheButton()
    {
        _pool.Failure = new InvalidOperationException("database");

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.NoNote, _card.State);
        Assert.True(_card.IsInviting);
        Assert.False(_card.HasError);
    }

    [Fact]
    public async Task AnIncompleteEmptyRead_NeverClaimsThatNothingHappened()
    {
        _pool.FailedSources = [DataPoolSourceKind.Call];

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.NoNote, _card.State);
    }

    [Fact]
    public async Task AnIncompleteReadWithANote_StillShowsTheNote()
    {
        _pool.FailedSources = [DataPoolSourceKind.Call];
        _pool.Add(Create(DataPoolSourceKind.Event, Today, "Blumen gegossen", 9) with { EventSource = EventSource.Manual });

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.Equal(TodayCardState.HasNote, _card.State);
    }

    [Fact]
    public async Task DisabledDailyLog_HidesTheCardAndReadsNothing()
    {
        _features.Disabled.Add(FeatureNames.DailyLog);

        await _card.LoadCommand.ExecuteAsync(null);

        Assert.False(_card.IsAvailable);
        Assert.False(_card.IsStandalone);
        Assert.Empty(_pool.Ranges);
    }

    [Fact]
    public void WithTheDiary_TheCardJoinsTheSummary()
    {
        Assert.True(_card.IsAvailable);
        Assert.False(_card.IsStandalone);
    }

    [Fact]
    public void WithoutTheDiary_TheCardStandsAlone()
    {
        _features.Disabled.Add(FeatureNames.Diary);

        _card.RefreshAvailability();

        Assert.True(_card.IsAvailable);
        Assert.True(_card.IsStandalone);
    }

    [Fact]
    public async Task OpenNote_GoesToTheLogEventPage()
    {
        await _card.OpenNoteCommand.ExecuteAsync(null);

        Assert.Equal(Routes.LogEvent, Assert.Single(_navigation.Visited));
        Assert.False(_card.HasError);
    }

    [Fact]
    public async Task OpenNote_ShowsAFriendlyErrorWhenNavigationFails()
    {
        var card = new DashboardTodayCardViewModel(
            _pool, _features, new ThrowingNavigation(), _prompts, new FixedTimeProvider(DateTimeOffset.UnixEpoch), NullLogger<DashboardTodayCardViewModel>.Instance);

        await card.OpenNoteCommand.ExecuteAsync(null);

        Assert.True(card.HasError);
        Assert.Equal(AppResources.ErrorGeneric, card.ErrorMessage);
    }

    private sealed class ThrowingNavigation : INavigationService
    {
        public Task GoToAsync(string route) => throw new InvalidOperationException("route");

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => throw new InvalidOperationException("route");

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => throw new InvalidOperationException("route");

        public Task GoBackAsync() => throw new InvalidOperationException("route");
    }
}
