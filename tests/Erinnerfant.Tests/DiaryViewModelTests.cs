using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DiaryViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeContactReminders _reminders = new();
    private readonly DiaryViewModel _diary;

    public DiaryViewModelTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
        var timeline = new DiaryTimelineViewModel(_pool, time, NullLogger<DiaryTimelineViewModel>.Instance);
        _diary = new DiaryViewModel(timeline, _reminders, NullLogger<DiaryViewModel>.Instance);
    }

    [Fact]
    public async Task Load_ShowsTheMostDueReminderAboveToday()
    {
        _reminders.Reminders.Add(new ContactReminder(Guid.NewGuid(), "Anna", "Ruf doch Anna an."));
        _reminders.Reminders.Add(new ContactReminder(Guid.NewGuid(), "Ben", "Ruf doch Ben an."));
        _pool.Add(Today, "Spaziergang", 9);

        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(1, _reminders.LastMaxCount);
        Assert.Equal("Ruf doch Anna an.", _diary.ContactReminder);
        Assert.True(_diary.HasContactReminder);
        Assert.Equal(Today, _diary.Timeline.SelectedDay);
        Assert.Equal("Spaziergang", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public async Task Load_WithoutDueReminder_HidesTheReminder()
    {
        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Null(_diary.ContactReminder);
        Assert.False(_diary.HasContactReminder);
    }

    [Fact]
    public async Task Load_WithFailingReminders_StillShowsTheTimeline()
    {
        _reminders.Failure = new InvalidOperationException("broken");
        _pool.Add(Today, "Arzt", 10);

        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ErrorGeneric, _diary.ErrorMessage);
        Assert.False(_diary.HasContactReminder);
        Assert.Equal("Arzt", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public void CreateLocation_NamesTheDiaryRouteAndTheDay()
    {
        Assert.Equal($"{Routes.Diary}?day=2026-12-09", DiaryViewModel.CreateLocation(new DateOnly(2026, 12, 9)));
    }

    [Fact]
    public void TryGetDay_ReadsTheDayOfACreatedLocation()
    {
        var query = new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2026-12-09" };

        Assert.True(DiaryViewModel.TryGetDay(query, out var day));
        Assert.Equal(new DateOnly(2026, 12, 9), day);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("09.12.2026")]
    [InlineData("gestern")]
    public void TryGetDay_IgnoresMissingOrInvalidDays(string? value)
    {
        var query = new Dictionary<string, object>();
        if (value is not null)
        {
            query[DiaryViewModel.DayQueryKey] = value;
        }

        Assert.False(DiaryViewModel.TryGetDay(query, out _));
    }

    [Fact]
    public async Task ApplyQuery_OpensTheRequestedDayOnTheNextLoad()
    {
        var day = Today.AddDays(-2);
        _pool.Add(day, "Konzert", 19);

        _diary.ApplyQuery(new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2026-12-09" });
        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(day, _diary.Timeline.SelectedDay);
        Assert.Equal("Konzert", Assert.Single(_diary.Timeline.Entries).Text);
    }

    [Fact]
    public async Task ApplyQuery_WithAFutureDay_OpensToday()
    {
        _diary.ApplyQuery(new Dictionary<string, object> { [DiaryViewModel.DayQueryKey] = "2027-01-01" });
        await _diary.LoadCommand.ExecuteAsync(null);

        Assert.Equal(Today, _diary.Timeline.SelectedDay);
        Assert.True(_diary.Timeline.IsToday);
    }

    private sealed class FakeContactReminders : IContactReminderService
    {
        public List<ContactReminder> Reminders { get; } = new();

        public Exception? Failure { get; set; }

        public int LastMaxCount { get; private set; }

        public Task<IReadOnlyList<ContactReminder>> GetDueRemindersAsync(int maxCount, CancellationToken cancellationToken = default)
        {
            LastMaxCount = maxCount;
            return Failure is null
                ? Task.FromResult<IReadOnlyList<ContactReminder>>(Reminders.Take(maxCount).ToList())
                : Task.FromException<IReadOnlyList<ContactReminder>>(Failure);
        }
    }
}
