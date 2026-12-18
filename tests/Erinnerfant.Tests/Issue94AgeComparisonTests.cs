using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #94 (decisions 9 and 10): the comparison covers score, accuracy and time per age group; no age distribution.</summary>
public sealed class Issue94AgeComparisonTests
{
    private static ScoreEntry Round(int? age, double score, double accuracy, double? relativeTime, bool completed = true, bool excluded = false) => new()
    {
        Id = Guid.NewGuid(),
        PlayerAgeYears = age,
        ScoreValue = score,
        Accuracy = accuracy,
        RelativeTime = relativeTime,
        IsCompleted = completed,
        IsExcludedFromScoring = excluded,
        SourceType = ScoreSourceType.Quiz
    };

    [Fact]
    public void TheComparison_CoversScoreAccuracyAndTimeOfTheAgeGroupOfTheRound()
    {
        var report = AgeComparisonReport.Summarize([Round(78, 50, 0.8, 1.0), Round(78, 70, 0.9, 1.4), Round(82, 90, 1.0, 0.5)]);

        var seventies = Assert.Single(report.Groups, g => g.Band.Group.MinAge == 70);
        Assert.Equal(60, seventies.Score!.Actual);
        Assert.Equal(0, seventies.Score.Position);
        Assert.Equal(85, seventies.Accuracy!.Actual);
        Assert.Equal(0, seventies.Accuracy.Position);
        Assert.Equal(1.2, seventies.Time!.Actual);
        Assert.Equal(0, seventies.Time.Position);
        var eighties = Assert.Single(report.Groups, g => g.Band.Group.MinAge == 80);
        Assert.Equal(1, eighties.Score!.Position);
        Assert.Equal(1, eighties.Accuracy!.Position);
        Assert.Equal(-1, eighties.Time!.Position);
    }

    [Fact]
    public void OnlyGroupsWithRoundsAppear_AndTheirNumberOfRoundsIsNotPartOfTheReport()
    {
        var report = AgeComparisonReport.Summarize([Round(78, 50, 0.8, 1.0)]);

        Assert.Equal([AgeGroups.All[2]], report.Groups.Select(g => g.Band.Group));
        Assert.True(report.HasData);
        Assert.DoesNotContain(typeof(AgeGroupComparison).GetProperties(), p => p.Name.Contains("Rounds", StringComparison.Ordinal) || p.Name.Contains("Unknown", StringComparison.Ordinal));
    }

    [Fact]
    public void RoundsWithoutAKnownAge_AbortedOrExcludedRounds_NeverCountTowardsTheBaseline()
    {
        var report = AgeComparisonReport.Summarize([Round(null, 10, 0.1, 3), Round(78, 10, 0.1, 3, completed: false), Round(78, 10, 0.1, 3, excluded: true), Round(78, 60, 0.9, 1.0)]);

        var group = Assert.Single(report.Groups);
        Assert.Equal(60, group.Score!.Actual);
        Assert.Equal(90, group.Accuracy!.Actual);
    }

    [Fact]
    public void WithoutAnyRoundOfAKnownAge_NothingIsCompared() =>
        Assert.False(AgeComparisonReport.Summarize([Round(null, 50, 0.8, 1.0)]).HasData);

    [Fact]
    public void TheTime_IsLeftOutForGamesWithoutAReferenceTime()
    {
        var group = Assert.Single(AgeComparisonReport.Summarize([Round(65, 70, 0.9, null)]).Groups);

        Assert.NotNull(group.Score);
        Assert.Null(group.Time);
    }

    [Fact]
    public void TheExpectedValues_AreDefinedForScoreAccuracyAndTimeOfEveryRange_AndDeclineWithAge()
    {
        var bands = AgeNormCatalog.Bands;

        Assert.All(bands, b =>
        {
            Assert.True(b.Score.Low < b.Score.High);
            Assert.True(b.Accuracy.Low < b.Accuracy.High && b.Accuracy.High <= 100);
            Assert.True(b.Time.Low < b.Time.High);
        });
        Assert.Equal(bands.Select(b => b.Score.High).OrderDescending(), bands.Select(b => b.Score.High));
        Assert.Equal(bands.Select(b => b.Accuracy.High).OrderDescending(), bands.Select(b => b.Accuracy.High));
        Assert.Equal(bands.Select(b => b.Time.High).Order(), bands.Select(b => b.Time.High));
    }

    [Fact]
    public async Task TheAdminPage_ShowsEveryValueAndLabelsTheExpectationsAsEstimates()
    {
        var stub = new AdminMetricsTests.MetricsStub { Ages = AgeComparisonReport.Summarize([Round(78, 50, 0.8, 1.0), Round(78, 70, 0.9, 1.4)]) };
        var viewModel = new AdminDashboardViewModel(stub, new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        viewModel.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Games).ToDictionary(p => p.Key, p => p.Value));

        await viewModel.LoadCommand.ExecuteAsync(null);

        var item = Assert.Single(viewModel.AgeGroups);
        Assert.Equal("70 bis 79 Jahre", item.Title);
        Assert.Equal(3, item.Lines.Count);
        Assert.StartsWith("Punkte: Ø 60 · erwartet (Schätzung) 55–80", item.Lines[0], StringComparison.Ordinal);
        Assert.Contains("im Vergleichsbereich", item.Lines[0], StringComparison.Ordinal);
        Assert.StartsWith("Genauigkeit: Ø 85 %", item.Lines[1], StringComparison.Ordinal);
        Assert.StartsWith("Zeit", item.Lines[2], StringComparison.Ordinal);
        Assert.All(item.Lines, l => Assert.Contains("Schätzung", l, StringComparison.Ordinal));
        Assert.Contains("vorläufige Schätzungen", AppResources.AdminAgeHint, StringComparison.Ordinal);
        Assert.True(viewModel.HasAgeData);
        Assert.False(viewModel.IsAgeDataEmpty);
    }

    [Fact]
    public async Task TheAdminPage_ShowsAHintWithoutRoundsOfKnownAge_AndNothingInTheTrainingSection()
    {
        var viewModel = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub(), new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        viewModel.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Games).ToDictionary(p => p.Key, p => p.Value));
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsAgeDataEmpty);
        Assert.Empty(viewModel.AgeGroups);

        var training = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub { Ages = AgeComparisonReport.Summarize([Round(78, 50, 0.8, 1.0)]) }, new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        training.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Training).ToDictionary(p => p.Key, p => p.Value));
        await training.LoadCommand.ExecuteAsync(null);
        Assert.False(training.ShowsRelativePerformance);
        Assert.Empty(training.AgeGroups);
    }
}
