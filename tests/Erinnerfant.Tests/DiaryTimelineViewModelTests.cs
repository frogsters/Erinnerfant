using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DiaryTimelineViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly FakeDataPoolService _pool = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
    private readonly DiaryTimelineViewModel _timeline;

    public DiaryTimelineViewModelTests()
    {
        _timeline = new DiaryTimelineViewModel(_pool, _time, NullLogger<DiaryTimelineViewModel>.Instance);
    }

    [Fact]
    public async Task Load_StartsOnTodayWithTodaysEntriesInOrder()
    {
        _pool.Add(Today, "Arzt", 14);
        _pool.Add(Today, "Spaziergang", 9);

        await _timeline.LoadCommand.ExecuteAsync(null);

        Assert.Equal(Today, _timeline.SelectedDay);
        Assert.True(_timeline.IsToday);
        Assert.Equal(AppResources.DiaryToday, _timeline.DayHeadline);
        Assert.Equal(new[] { "Spaziergang", "Arzt" }, _timeline.Entries.Select(e => e.Text));
        Assert.False(_timeline.IsEmpty);
        Assert.False(_timeline.NextDayCommand.CanExecute(null));
    }

    [Fact]
    public async Task Load_OnToday_PreviewsTheLatestFourEntriesOfYesterday()
    {
        var yesterday = Today.AddDays(-1);
        foreach (var hour in new[] { 8, 9, 10, 11, 12, 13 })
        {
            _pool.Add(yesterday, $"Gestern {hour}", hour);
        }

        _pool.Add(Today.AddDays(-2), "Vorgestern", 10);

        await _timeline.LoadCommand.ExecuteAsync(null);

        Assert.True(_timeline.HasYesterdayPreview);
        Assert.Equal(DiaryTimelineViewModel.YesterdayPreviewCount, _timeline.YesterdayPreview.Count);
        Assert.Equal(new[] { "Gestern 10", "Gestern 11", "Gestern 12", "Gestern 13" }, _timeline.YesterdayPreview.Select(e => e.Text));
        Assert.True(_timeline.IsEmpty);
        Assert.Equal(AppResources.DiaryEmptyToday, _timeline.EmptyText);
        Assert.Equal(new DataPoolRange(yesterday, Today), Assert.Single(_pool.Ranges));
    }

    [Fact]
    public async Task Load_WithEmptyYesterday_HidesThePreview()
    {
        await _timeline.LoadCommand.ExecuteAsync(null);

        Assert.False(_timeline.HasYesterdayPreview);
    }

    [Fact]
    public async Task PreviousDay_ShowsTheDayBeforeWithoutPreview()
    {
        var yesterday = Today.AddDays(-1);
        _pool.Add(yesterday, "Kuchen gebacken", 10);
        await _timeline.LoadCommand.ExecuteAsync(null);

        await _timeline.PreviousDayCommand.ExecuteAsync(null);

        Assert.Equal(yesterday, _timeline.SelectedDay);
        Assert.False(_timeline.IsToday);
        Assert.Equal(AppResources.DiaryYesterday, _timeline.DayHeadline);
        Assert.Equal("Kuchen gebacken", Assert.Single(_timeline.Entries).Text);
        Assert.False(_timeline.HasYesterdayPreview);
        Assert.True(_timeline.NextDayCommand.CanExecute(null));
        Assert.Equal(DataPoolRange.ForDay(yesterday), _pool.Ranges[^1]);
    }

    [Fact]
    public async Task PreviousDay_OnAnEmptyPastDay_ShowsTheCalmEmptyMessage()
    {
        await _timeline.PreviousDayCommand.ExecuteAsync(null);
        await _timeline.PreviousDayCommand.ExecuteAsync(null);
        await _timeline.PreviousDayCommand.ExecuteAsync(null);

        Assert.Equal(Today.AddDays(-3), _timeline.SelectedDay);
        Assert.Equal(string.Format(AppResources.DiaryDaysAgoFormat, 3), _timeline.DayHeadline);
        Assert.True(_timeline.IsEmpty);
        Assert.Equal(AppResources.DiaryEmptyDay, _timeline.EmptyText);
    }

    [Fact]
    public async Task NextDay_MovesForwardButNeverPastToday()
    {
        await _timeline.PreviousDayCommand.ExecuteAsync(null);
        await _timeline.PreviousDayCommand.ExecuteAsync(null);

        await _timeline.NextDayCommand.ExecuteAsync(null);
        Assert.Equal(Today.AddDays(-1), _timeline.SelectedDay);

        await _timeline.NextDayCommand.ExecuteAsync(null);
        Assert.Equal(Today, _timeline.SelectedDay);
        Assert.False(_timeline.NextDayCommand.CanExecute(null));

        _timeline.NextDayCommand.Execute(null);
        Assert.Equal(Today, _timeline.SelectedDay);
    }

    [Fact]
    public async Task GoToToday_JumpsBackFromAnyPastDayInOneTap()
    {
        for (var i = 0; i < 40; i++)
        {
            await _timeline.PreviousDayCommand.ExecuteAsync(null);
        }

        _pool.Add(Today, "Heute passiert", 10);
        _pool.Add(Today.AddDays(-1), "Gestern passiert", 10);

        await _timeline.GoToTodayCommand.ExecuteAsync(null);

        Assert.Equal(Today, _timeline.SelectedDay);
        Assert.Equal("Heute passiert", Assert.Single(_timeline.Entries).Text);
        Assert.Equal("Gestern passiert", Assert.Single(_timeline.YesterdayPreview).Text);
    }

    [Fact]
    public async Task ShowYesterday_OpensYesterdayFromThePreview()
    {
        await _timeline.LoadCommand.ExecuteAsync(null);

        await _timeline.ShowYesterdayCommand.ExecuteAsync(null);

        Assert.Equal(Today.AddDays(-1), _timeline.SelectedDay);
    }

    [Fact]
    public async Task Load_AfterMidnight_FollowsTheNewDayOnlyWhenTodayWasShown()
    {
        await _timeline.LoadCommand.ExecuteAsync(null);
        _time.Now = _time.Now.AddDays(1);

        await _timeline.LoadCommand.ExecuteAsync(null);
        Assert.Equal(Today.AddDays(1), _timeline.SelectedDay);

        await _timeline.PreviousDayCommand.ExecuteAsync(null);
        _time.Now = _time.Now.AddDays(1);
        await _timeline.LoadCommand.ExecuteAsync(null);
        Assert.Equal(Today, _timeline.SelectedDay);
    }

    [Fact]
    public async Task Load_WithAFailedSource_ShowsTheRestAndAHint()
    {
        _pool.Add(Today, "Spaziergang", 9);
        _pool.FailedSources = [DataPoolSourceKind.Appointment];

        await _timeline.LoadCommand.ExecuteAsync(null);

        Assert.True(_timeline.IsIncomplete);
        Assert.Single(_timeline.Entries);
        Assert.False(_timeline.HasError);
    }

    [Fact]
    public async Task Load_WhenThePoolThrows_ShowsAFriendlyErrorInsteadOfCrashing()
    {
        _pool.Failure = new InvalidOperationException("Datenbank kaputt");

        await _timeline.LoadCommand.ExecuteAsync(null);

        Assert.True(_timeline.HasError);
        Assert.Equal(AppResources.ErrorGeneric, _timeline.ErrorMessage);
        Assert.False(_timeline.IsBusy);
    }

    [Fact]
    public async Task FastNavigation_OnlyTheLatestLoadUpdatesTheTimeline()
    {
        var yesterday = Today.AddDays(-1);
        _pool.Add(yesterday, "Gestern", 10);
        _pool.Add(Today, "Heute", 10);
        var slowLoad = new TaskCompletionSource();
        _pool.Gate = slowLoad.Task;

        var stale = _timeline.LoadCommand.ExecuteAsync(null);
        _pool.Gate = null;
        await _timeline.PreviousDayCommand.ExecuteAsync(null);
        slowLoad.SetResult();
        await stale;

        Assert.Equal(yesterday, _timeline.SelectedDay);
        Assert.Equal("Gestern", Assert.Single(_timeline.Entries).Text);
    }

    private sealed class FakeDataPoolService : IDataPoolService
    {
        private readonly List<DataPoolEntry> _entries = new();

        public List<DataPoolRange> Ranges { get; } = new();

        public IReadOnlyList<DataPoolSourceKind> FailedSources { get; set; } = [];

        public Exception? Failure { get; set; }

        public Task? Gate { get; set; }

        public void Add(DateOnly day, string title, int hour)
        {
            var local = day.ToDateTime(new TimeOnly(hour, 0));
            _entries.Add(new DataPoolEntry
            {
                Kind = DataPoolSourceKind.Event,
                SourceEntityId = Guid.NewGuid(),
                TimestampUtc = local,
                LocalTime = local,
                Title = title
            });
        }

        public Task<DataPoolResult> GetDayAsync(DateOnly day, CancellationToken cancellationToken = default) =>
            GetEntriesAsync(DataPoolRange.ForDay(day), null, cancellationToken);

        public async Task<DataPoolResult> GetEntriesAsync(
            DataPoolRange range,
            IReadOnlyCollection<DataPoolSourceKind>? sources = null,
            CancellationToken cancellationToken = default)
        {
            Ranges.Add(range);
            if (Gate is { } gate)
            {
                await gate;
            }

            if (Failure is not null)
            {
                throw Failure;
            }

            var entries = _entries.Where(e => range.Contains(e.Day)).OrderBy(e => e.LocalTime).ToList();
            return new DataPoolResult(entries, FailedSources);
        }

        public Task<IReadOnlyList<DataPoolContact>> GetContactsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DataPoolContact>>([]);
    }
}
