using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using static Erinnerfant.Tests.QuizTestData;

namespace Erinnerfant.Tests;

/// <summary>Issue #57: the admin dashboard shows the games' mean values relative to their level references.</summary>
public sealed class Issue57DashboardTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Summarize_AveragesTheRelativeValuesPerGameAndSkipsRowsWithoutThem()
    {
        var puzzle1 = Score(Now, 80, 1);
        puzzle1.RelativeTime = 1.0;
        puzzle1.RelativeMoves = 1.5;
        var puzzle2 = Score(Now, 80, 1);
        puzzle2.RelativeTime = 2.0;
        var legacy = Score(Now, 80, 1);
        var drawing = Score(Now, 80, 1);
        drawing.QuizType = QuizType.Drawing;
        drawing.RelativeDeviation = 0.8;

        var summary = GameRelativePerformance.Summarize([drawing, puzzle1, legacy, puzzle2]);

        Assert.Equal(
            [new GameRelativePerformance(QuizType.ImagePuzzle, 2, 1.5, 1.5, null), new GameRelativePerformance(QuizType.Drawing, 1, null, null, 0.8)],
            summary);
    }

    [Fact]
    public async Task AdminDashboard_ShowsTheRelativeValuesPerGame()
    {
        var metrics = new AdminMetricsTests.MetricsStub { Relative = [new GameRelativePerformance(QuizType.ImagePuzzle, 3, 1.4, 1.25, null)] };
        var viewModel = new AdminDashboardViewModel(metrics, new ProfileAnswerRepositoryStub(), new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        Assert.True(viewModel.IsRelativePerformanceEmpty);

        await viewModel.LoadCommand.ExecuteAsync(null);

        var item = Assert.Single(viewModel.RelativePerformance);
        Assert.True(viewModel.HasRelativePerformance);
        Assert.Equal(AppResources.GamesImagePuzzleTitle, item.Title);
        Assert.Equal(
            string.Join(" · ", string.Format(AppResources.AdminRelativeTimeFormat, 1.25.ToString("0.0#")), string.Format(AppResources.AdminRelativeMovesFormat, 1.4.ToString("0.0#"))),
            item.Values);
        Assert.Equal(string.Format(AppResources.AdminRelativeRoundsFormat, 3), item.RoundsText);
    }
}
