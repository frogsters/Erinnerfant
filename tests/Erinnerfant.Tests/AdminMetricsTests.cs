using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Metrics;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class AdminMetricsTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Theory]
    [InlineData(MetricRange.SevenDays, 7, MetricBucketSize.Day, "2026-12-05")]
    [InlineData(MetricRange.OneMonth, 30, MetricBucketSize.Day, "2026-11-12")]
    [InlineData(MetricRange.ThreeMonths, 13, MetricBucketSize.Week, "2026-09-14")]
    [InlineData(MetricRange.OneYear, 12, MetricBucketSize.Month, "2026-01-01")]
    [InlineData(MetricRange.ThreeYears, 36, MetricBucketSize.Month, "2024-01-01")]
    public void Buckets_CoverEveryRangeUpToToday(MetricRange range, int count, MetricBucketSize size, string firstDay)
    {
        var buckets = MetricAggregator.CreateBuckets(range, Today);

        Assert.Equal(count, buckets.Count);
        Assert.Equal(size, MetricAggregator.GetBucketSize(range));
        Assert.Equal(DateOnly.Parse(firstDay), buckets[0].Start);
        Assert.Equal(Today, buckets[^1].End);
        Assert.All(buckets.Zip(buckets.Skip(1)), pair => Assert.Equal(pair.First.End.AddDays(1), pair.Second.Start));
    }

    [Fact]
    public void Weeks_StartOnMonday()
    {
        var buckets = MetricAggregator.CreateBuckets(MetricRange.ThreeMonths, Today);

        Assert.All(buckets, b => Assert.Equal(DayOfWeek.Monday, b.Start.DayOfWeek));
        Assert.Equal(new DateOnly(2026, 12, 7), buckets[^1].Start);
    }

    [Theory]
    [InlineData(MetricRange.SevenDays)]
    [InlineData(MetricRange.OneMonth)]
    [InlineData(MetricRange.ThreeMonths)]
    [InlineData(MetricRange.OneYear)]
    [InlineData(MetricRange.ThreeYears)]
    public void Samples_AreSummedIntoTheirBucketsAndOlderOnesAreLeftOut(MetricRange range)
    {
        MetricSample[] samples =
        [
            new(Today, MetricKind.Calls, 1),
            new(Today, MetricKind.Calls, 1),
            new(Today.AddDays(-1), MetricKind.GameMinutes, 12.5),
            new(Today.AddYears(-4), MetricKind.Calls, 1)
        ];

        var report = MetricAggregator.Aggregate(range, Today, samples, new TamagotchiOptions());

        Assert.Equal(2, report.For(MetricKind.Calls).Total);
        Assert.Equal(2, report.For(MetricKind.Calls).Points[^1].Value);
        Assert.Equal(12.5, report.For(MetricKind.GameMinutes).Total);
        Assert.Equal(2d / report.For(MetricKind.Calls).Points.Count, report.For(MetricKind.Calls).Average, 6);
        Assert.True(report.HasData);
    }

    [Fact]
    public void Activity_IsTheFulfillmentOfTheElephantScaledToEachPoint()
    {
        MetricSample[] samples =
        [
            new(Today, MetricKind.Calls, 1),
            new(Today, MetricKind.Places, 1),
            new(Today, MetricKind.Diary, 1),
            new(Today, MetricKind.GameMinutes, 10)
        ];

        var report = MetricAggregator.Aggregate(MetricRange.SevenDays, Today, samples, new TamagotchiOptions());

        Assert.Equal(100, report.For(MetricKind.Activity).Points[^1].Value);
        Assert.Equal(0, report.For(MetricKind.Activity).Points[0].Value);
    }

    [Fact]
    public void WithoutHistory_TheReportIsEmpty()
    {
        var report = MetricAggregator.Aggregate(MetricRange.OneYear, Today, [], new TamagotchiOptions());

        Assert.False(report.HasData);
        Assert.Equal(Enum.GetValues<MetricKind>(), report.Series.Select(s => s.Kind));
    }

    [Fact]
    public async Task Service_CountsCallsPlacesDiaryAndPlayTimeButNeverScores()
    {
        var pool = new FakeDataPoolService();
        var at = Today.ToDateTime(new TimeOnly(10, 0));
        pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Call, SourceEntityId = Guid.NewGuid(), TimestampUtc = at, LocalTime = at, Title = "Anna", Duration = TimeSpan.FromMinutes(5), CallDirection = CallDirection.Outgoing, RelatedContactId = Guid.NewGuid() });
        pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Call, SourceEntityId = Guid.NewGuid(), TimestampUtc = at, LocalTime = at, Title = "Kurz", Duration = TimeSpan.FromSeconds(5), CallDirection = CallDirection.Outgoing, RelatedContactId = Guid.NewGuid() });
        pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Place, SourceEntityId = Guid.NewGuid(), TimestampUtc = at, LocalTime = at, Title = "Apotheke" });
        pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Event, SourceEntityId = Guid.NewGuid(), TimestampUtc = at, LocalTime = at, Title = "Spaziergang", EventSource = EventSource.Manual });
        pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Event, SourceEntityId = Guid.NewGuid(), TimestampUtc = at, LocalTime = at, Title = "Termin", EventSource = EventSource.Calendar });
        var scores = new ScoreStub(new ScoreEntry { Id = Guid.NewGuid(), RecordedAtUtc = at, DurationSeconds = 600, ScoreValue = 3, SourceType = ScoreSourceType.Quiz });
        var service = new AdminMetricsService(
            pool, scores, new ProfileAnswerRepositoryStub(), new DiceRoundStub(), new FakeSettingsService(), new FixedTimeProvider(new DateTimeOffset(at.AddHours(2), TimeSpan.Zero)), new TamagotchiOptions(), NullLogger<AdminMetricsService>.Instance);

        var report = await service.GetReportAsync(MetricRange.OneMonth);

        Assert.Equal((1, 1, 1, 10), (report.For(MetricKind.Calls).Total, report.For(MetricKind.Places).Total, report.For(MetricKind.Diary).Total, report.For(MetricKind.GameMinutes).Total));
        Assert.Equal(new DataPoolRange(Today.AddDays(-29), Today), Assert.Single(pool.Ranges));
    }

    [Fact]
    public async Task ViewModel_OffersAllFiveRangesAndReloadsWhenOneIsChosen()
    {
        var metrics = new MetricsStub();
        var admin = new FakeAdminSession();
        var viewModel = new AdminDashboardViewModel(metrics, admin, NullLogger<AdminDashboardViewModel>.Instance);

        Assert.Equal(["7 Tage", "1 Monat", "3 Monate", "1 Jahr", "3 Jahre"], viewModel.RangeGroup.Options.Select(o => o.Title));
        Assert.Equal(["7 T", "1 M", "3 M", "1 J", "3 J"], viewModel.RangeGroup.Options.Select(o => o.ShortTitle));
        Assert.Equal("7 Tage, " + AppResources.CommonSelectedHint, viewModel.RangeGroup.Options[0].AccessibleName);
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.True(viewModel.IsEmpty);

        viewModel.RangeGroup.Options[4].SelectCommand.Execute(null);

        Assert.Equal([MetricRange.SevenDays, MetricRange.ThreeYears], metrics.Requested);
        Assert.Equal(36, viewModel.Points.Count);
    }

    [Fact]
    public async Task ViewModel_ShowsTheSumAndAverageOfTheChosenKeyFigure()
    {
        var admin = new FakeAdminSession();
        var viewModel = new AdminDashboardViewModel(new MetricsStub([new(Today, MetricKind.Calls, 3)]), admin, NullLogger<AdminDashboardViewModel>.Instance);
        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.Metrics.Single(o => o.Kind == MetricKind.Calls).ToggleCommand.Execute(null);
        viewModel.Metrics.Single(o => o.Kind == MetricKind.Activity).ToggleCommand.Execute(null);

        Assert.True(viewModel.HasData);
        Assert.Equal(string.Format(AppResources.AdminDashboardTotalFormat, "3"), viewModel.TotalText);
        Assert.Contains(AppResources.MetricBucketDay, viewModel.AverageText);
        Assert.Equal(3, viewModel.Points[^1].Value);
        Assert.Equal("11.12.", viewModel.Points[^1].Label);
    }

    internal sealed class MetricsStub(params MetricSample[] samples) : IAdminMetricsService
    {
        public List<MetricRange> Requested { get; } = new();

        public List<MetricWindow> Windows { get; } = new();

        public Task<AdminMetricsReport> GetReportAsync(MetricRange range, MetricWindow window = MetricWindow.Days30, CancellationToken cancellationToken = default)
        {
            Requested.Add(range);
            Windows.Add(window);
            return Task.FromResult(MetricAggregator.Aggregate(range, Today, samples, new TamagotchiOptions(), Cognitive, window));
        }

        public CognitiveMetricInputs? Cognitive { get; init; }

        public IReadOnlyList<GameRelativePerformance> Relative { get; init; } = [];

        public AgeComparisonReport Ages { get; set; } = AgeComparisonReport.Summarize([]);

        public Task<AgeComparisonReport> GetAgeComparisonAsync(MetricRange range, CancellationToken cancellationToken = default) =>
            Task.FromResult(Ages);

        public Task<IReadOnlyList<GameRelativePerformance>> GetRelativePerformanceAsync(MetricRange range, CancellationToken cancellationToken = default) =>
            Task.FromResult(Relative);
    }

    private sealed class ScoreStub(params ScoreEntry[] scores) : Erinnerfant.Data.IScoreRepository
    {
        public Task AddScoreAsync(ScoreEntry entry) => throw new NotSupportedException();

        public Task AddAbortAsync(GameAbortEntry entry) => throw new NotSupportedException();

        public Task<IReadOnlyList<ScoreEntry>> GetScoresAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            Task.FromResult<IReadOnlyList<ScoreEntry>>(scores.Where(s => s.RecordedAtUtc >= fromUtc).ToList());

        public Task<IReadOnlyList<ScoreEntry>> GetLatestScoresAsync(QuizType quizType, int count) => throw new NotSupportedException();

        public Task<IReadOnlyList<GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false) =>
            throw new NotSupportedException();

        public Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded) => throw new NotSupportedException();
    }

    internal sealed class DiceRoundStub(params DiceQuizRoundRecord[] rounds) : Erinnerfant.Data.IDiceQuizRoundRepository
    {
        public Task AddAsync(DiceQuizRoundRecord record) => throw new NotSupportedException();

        public Task<IReadOnlyList<DiceQuizRoundRecord>> GetRecentAsync(int count) => Task.FromResult<IReadOnlyList<DiceQuizRoundRecord>>(rounds.Take(count).ToList());

        public Task<IReadOnlyList<DiceQuizRoundRecord>> GetSinceAsync(DateTime fromUtc) =>
            Task.FromResult<IReadOnlyList<DiceQuizRoundRecord>>(rounds.Where(r => r.RecordedAtUtc >= fromUtc).ToList());
    }
}
