using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #94 (decisions 1 to 5): windows, sliding windows, both best-round curves and the two value axes.</summary>
public sealed class Issue94MetricDecisionTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static IReadOnlyList<MetricBucket> Week => MetricAggregator.CreateBuckets(MetricRange.SevenDays, Today);

    private static (DateOnly, ScoreEntry) Score(int daysAgo, double value, CognitiveDimension dimension = CognitiveDimension.ShortTermMemory, QuizType game = QuizType.ImagePuzzle) =>
        (Today.AddDays(-daysAgo), new ScoreEntry
        {
            Id = Guid.NewGuid(),
            ScoreValue = value,
            CognitiveDimension = dimension,
            QuizType = game,
            IsCompleted = true,
            SourceType = ScoreSourceType.Quiz,
            RecordedAtUtc = Today.AddDays(-daysAgo).ToDateTime(new TimeOnly(10, 0))
        });

    [Theory]
    [InlineData(MetricWindow.Days30, 80)]
    [InlineData(MetricWindow.Days90, 52)]
    [InlineData(MetricWindow.Days365, 42.2)]
    public void TheScore_LooksBackOverTheChosenWindow(MetricWindow window, double expected)
    {
        var inputs = new CognitiveMetricInputs([Score(200, 20), Score(60, 40), Score(0, 80)], [], []);

        var series = CognitiveMetricCalculator.CognitiveScore(Week, inputs, window);

        Assert.Equal(expected, series.Points[^1].Value);
    }

    [Fact]
    public void TheScorePerDimension_FollowsTheSameWindow()
    {
        var inputs = new CognitiveMetricInputs([Score(60, 40, CognitiveDimension.Reaction, QuizType.ReactionTest), Score(0, 80, CognitiveDimension.Reaction, QuizType.ReactionTest)], [], []);

        var (_, dimensions) = CognitiveMetricCalculator.Build(Week, inputs, MetricWindow.Days90);

        Assert.Equal(52, dimensions[CognitiveDimension.Reaction].Points[^1].Value);
    }

    [Fact]
    public void TheMetricWindowOfTheReport_ReachesTheScoreAndTheStabilityCurves()
    {
        var cognitive = new CognitiveMetricInputs([Score(60, 40), Score(0, 80)], [(Today.AddDays(-60), false), (Today, true)], []);

        var thirty = MetricAggregator.Aggregate(MetricRange.SevenDays, Today, [], new TamagotchiOptions(), cognitive, MetricWindow.Days30);
        var ninety = MetricAggregator.Aggregate(MetricRange.SevenDays, Today, [], new TamagotchiOptions(), cognitive, MetricWindow.Days90);

        Assert.Equal(80, thirty.For(MetricKind.CognitiveScore).Points[^1].Value);
        Assert.Equal(52, ninety.For(MetricKind.CognitiveScore).Points[^1].Value);
        Assert.Equal(100, thirty.For(MetricKind.ProfileStability).Points[^1].Value);
        Assert.Equal(50, ninety.For(MetricKind.ProfileStability).Points[^1].Value);
    }

    [Theory]
    [InlineData(MetricWindow.Days30, 100, false)]
    [InlineData(MetricWindow.Days90, 50, true)]
    [InlineData(MetricWindow.Days365, 50, true)]
    public void TheProfileStability_IsASlidingWindowOfTheChosenLength(MetricWindow window, double lastPoint, bool earlierPointHasValue)
    {
        var inputs = new CognitiveMetricInputs([], [(Today.AddDays(-60), false), (Today, true)], []);

        var series = CognitiveMetricCalculator.ProfileStability(Week, inputs, window);

        Assert.Equal(lastPoint, series.Points[^1].Value);
        Assert.Equal(earlierPointHasValue, series.Points[^4].HasValue);
        if (earlierPointHasValue)
        {
            Assert.Equal(0, series.Points[^4].Value);
        }
    }

    [Fact]
    public void TheDistractionResistance_UsesASlidingWindowOf14Days_SoThe7DayViewHasValues()
    {
        // The two rounds lie 10 and 9 days back, outside the 7 days of the view but inside the window of every point.
        var inputs = new CognitiveMetricInputs([], [], [(Today.AddDays(-10), 2, 1.0), (Today.AddDays(-9), 8, 0.5)]);

        var series = CognitiveMetricCalculator.DistractionResistance(Week, inputs);

        Assert.Equal(14, CognitiveMetricCalculator.DistractionWindowDays);
        Assert.Equal(7, series.Points.Count);
        Assert.Equal(50, series.Points[0].Value);
        Assert.True(series.Points[0].HasValue);
        Assert.All(series.Points.Take(4), p => Assert.True(p.HasValue));
    }

    [Fact]
    public void TheDistractionResistance_IgnoresRoundsOlderThanTheWindow()
    {
        var inputs = new CognitiveMetricInputs([], [], [(Today.AddDays(-20), 2, 1.0), (Today.AddDays(-19), 8, 0.5)]);

        var series = CognitiveMetricCalculator.DistractionResistance(Week, inputs);

        Assert.All(series.Points, p => Assert.False(p.HasValue));
    }

    [Fact]
    public void TheBestRoundCurve_AndTheAverageCurve_BothComparedWithTheRunningBest()
    {
        var inputs = new CognitiveMetricInputs([Score(10, 80), Score(1, 60), Score(1, 90), Score(0, 45), Score(0, 60)], [], []);

        var best = CognitiveMetricCalculator.PersonalBest(Week, inputs);
        var average = CognitiveMetricCalculator.PersonalBestAverage(Week, inputs);

        Assert.Equal(MetricKind.PersonalBest, best.Kind);
        Assert.Equal(MetricKind.PersonalBestAverage, average.Kind);
        Assert.Equal(100, best.Points[^2].Value);
        Assert.Equal(83.3, average.Points[^2].Value);
        Assert.Equal(66.7, best.Points[^1].Value);
        Assert.Equal(58.3, average.Points[^1].Value);
        Assert.All(Enumerable.Range(0, 7), i => Assert.True(average.Points[i].Value <= best.Points[i].Value));
    }

    [Fact]
    public void TheAverageCurve_IsAGapWithoutFinishedRounds()
    {
        var series = CognitiveMetricCalculator.PersonalBestAverage(Week, new CognitiveMetricInputs([], [], []));

        Assert.All(series.Points, p => Assert.False(p.HasValue));
    }

    [Fact]
    public void BothBestCurves_ArePartOfTheGamesSectionWithTheirOwnTitlesAndColors()
    {
        Assert.Contains(MetricKind.PersonalBestAverage, AdminMetricsSections.MetricsOf(AdminMetricsSections.Games));
        Assert.Equal("Nähe zur Bestleistung (beste Runde)", AdminDashboardViewModel.GetMetricTitle(MetricKind.PersonalBest));
        Assert.Equal("Nähe zur Bestleistung (Durchschnitt)", AdminDashboardViewModel.GetMetricTitle(MetricKind.PersonalBestAverage));
        Assert.NotEqual(AdminDashboardViewModel.GetMetricShortTitle(MetricKind.PersonalBest), AdminDashboardViewModel.GetMetricShortTitle(MetricKind.PersonalBestAverage));
        Assert.NotEqual(MetricColors.Key(MetricKind.PersonalBest), MetricColors.Key(MetricKind.PersonalBestAverage));
        Assert.Equal(AppResources.MetricPersonalBestAverage, AdminDashboardViewModel.GetMetricTitle(MetricKind.PersonalBestAverage));
    }

    [Fact]
    public void TheAxisPlan_PutsTheFirstSelectedUnitOnTheLeftAndTheNextOneOnTheRight()
    {
        var plan = MetricAxisPlan.Create([MetricKind.CognitiveScore, MetricKind.DistractionResistance, MetricKind.ProfileStability]);

        Assert.Equal(MetricUnit.Points, plan.Left);
        Assert.Equal(MetricUnit.Percent, plan.Right);
        Assert.False(plan.UsesRightAxis(MetricKind.CognitiveScore));
        Assert.True(plan.UsesRightAxis(MetricKind.DistractionResistance));
        Assert.True(plan.UsesRightAxis(MetricKind.ProfileStability));
        Assert.Null(MetricAxisPlan.Create([MetricKind.Calls, MetricKind.Places]).Right);
    }

    [Fact]
    public void AThirdUnit_CannotBeSelected()
    {
        Assert.True(MetricAxisPlan.CanSelect([MetricKind.CognitiveScore], MetricKind.GameMinutes));
        Assert.True(MetricAxisPlan.CanSelect([MetricKind.CognitiveScore, MetricKind.DistractionResistance], MetricKind.ProfileStability));
        Assert.False(MetricAxisPlan.CanSelect([MetricKind.CognitiveScore, MetricKind.DistractionResistance], MetricKind.GameMinutes));
    }

    [Fact]
    public async Task ScoreInPointsOnTheLeft_AndDistractionResistanceInPercentOnTheRight()
    {
        var viewModel = await LoadedGamesAsync();
        Select(viewModel, MetricKind.CognitiveScore);
        Select(viewModel, MetricKind.GameMinutes);

        Select(viewModel, MetricKind.DistractionResistance);

        Assert.Equal([MetricKind.CognitiveScore, MetricKind.DistractionResistance], viewModel.SelectedMetrics);
        Assert.Equal(AppResources.MetricUnitPoints, viewModel.LeftAxis.Unit);
        Assert.Equal(AppResources.MetricUnitPercent, viewModel.RightAxis!.Unit);
        Assert.Equal(100, viewModel.LeftAxis.Maximum);
        Assert.Equal(100, viewModel.RightAxis.Maximum);
        Assert.Equal([false, true], viewModel.ChartSeries.Select(s => s.UsesRightAxis));
        Assert.Equal(string.Format(AppResources.AdminDashboardAxesFormat, AppResources.MetricUnitPoints, AppResources.MetricUnitPercent), viewModel.AxisHint);
    }

    [Fact]
    public async Task TheChipsOfAThirdUnit_AreDisabledWithAHint_AndComeBackWhenACurveIsRemoved()
    {
        var viewModel = await LoadedGamesAsync();
        Assert.False(viewModel.HasDisabledMetrics);

        // Play time (minutes) and score (points) are selected; a percentage would be a third unit.
        Select(viewModel, MetricKind.CognitiveScore);
        var percent = viewModel.Metrics.Single(m => m.Kind == MetricKind.PersonalBest);
        Assert.False(percent.IsEnabled);
        Assert.True(viewModel.HasDisabledMetrics);
        Assert.Contains(AppResources.MetricChipUnavailableHint, percent.AccessibleName, StringComparison.Ordinal);

        percent.ToggleCommand.Execute(null);
        Assert.DoesNotContain(MetricKind.PersonalBest, viewModel.SelectedMetrics);

        Select(viewModel, MetricKind.GameMinutes);
        Assert.True(percent.IsEnabled);
        Assert.False(viewModel.HasDisabledMetrics);
    }

    [Fact]
    public async Task TheLeftAxisKeepsTheUnitOfTheCurveSelectedFirst_WhenTheFirstOneIsRemoved()
    {
        var viewModel = await LoadedGamesAsync();
        Select(viewModel, MetricKind.CognitiveScore);
        Select(viewModel, MetricKind.GameMinutes);

        Assert.Equal(AppResources.MetricUnitPoints, viewModel.LeftAxis.Unit);
        Assert.Null(viewModel.RightAxis);
        Assert.Equal([MetricKind.CognitiveScore], viewModel.SelectedMetrics);
    }

    [Fact]
    public async Task TheWindowChips_AreSingleSelectAndReloadTheReportWithTheWindow()
    {
        var stub = new AdminMetricsTests.MetricsStub();
        var viewModel = new AdminDashboardViewModel(stub, new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        viewModel.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Games).ToDictionary(p => p.Key, p => p.Value));
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["30 Tage", "90 Tage", "365 Tage"], viewModel.WindowGroup.Options.Select(o => o.Title));
        Assert.Equal([true, false, false], viewModel.WindowGroup.Options.Select(o => o.IsSelected));

        viewModel.WindowGroup.Options[2].SelectCommand.Execute(null);

        Assert.Equal([false, false, true], viewModel.WindowGroup.Options.Select(o => o.IsSelected));
        Assert.Equal(MetricWindow.Days365, stub.Windows[^1]);
    }

    [Fact]
    public async Task TheWindowChoice_IsOnlyOfferedWhileAFigureThatUsesItIsSelected()
    {
        var viewModel = await LoadedGamesAsync();
        Assert.False(viewModel.ShowsWindowChoice);

        Select(viewModel, MetricKind.CognitiveScore);
        Assert.True(viewModel.ShowsWindowChoice);

        Select(viewModel, MetricKind.CognitiveScore);
        Select(viewModel, MetricKind.ProfileStability);
        Assert.True(viewModel.ShowsWindowChoice);
    }

    [Fact]
    public async Task TheScore_CanBeNarrowedToOneDimension()
    {
        var inputs = new CognitiveMetricInputs([Score(0, 80), Score(0, 40, CognitiveDimension.Reaction, QuizType.ReactionTest)], [], []);
        var stub = new AdminMetricsTests.MetricsStub() { Cognitive = inputs };
        var viewModel = new AdminDashboardViewModel(stub, new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        viewModel.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Games).ToDictionary(p => p.Key, p => p.Value));
        await viewModel.LoadCommand.ExecuteAsync(null);
        Select(viewModel, MetricKind.CognitiveScore);

        Assert.True(viewModel.ShowsDimensionChoice);
        Assert.Equal(["Alle", "Reaktion", "Kurzzeitgedächtnis"], viewModel.DimensionGroup.Options.Select(o => o.Title));
        var score = viewModel.ChartSeries.Single(s => s.ColorKey == MetricColors.Key(MetricKind.CognitiveScore));
        Assert.Equal(60, score.Values[^1]);

        viewModel.DimensionGroup.Options.Single(o => o.Title == "Reaktion").SelectCommand.Execute(null);

        Assert.Equal(40, viewModel.ChartSeries.Single(s => s.ColorKey == MetricColors.Key(MetricKind.CognitiveScore)).Values[^1]);
        Assert.Contains("Reaktion", viewModel.Legend.Single(l => l.ColorKey == MetricColors.Key(MetricKind.CognitiveScore)).Title, StringComparison.Ordinal);
    }

    private static void Select(AdminDashboardViewModel viewModel, MetricKind kind) =>
        viewModel.Metrics.Single(m => m.Kind == kind).ToggleCommand.Execute(null);

    private static async Task<AdminDashboardViewModel> LoadedGamesAsync()
    {
        var viewModel = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub(), new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        viewModel.ApplyQuery(AdminMetricsSections.Query(AdminMetricsSections.Games).ToDictionary(p => p.Key, p => p.Value));
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }
}
