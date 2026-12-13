using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #84: own color per key figure and several curves overlaid in one chart.</summary>
public sealed class Issue84MetricOverlayTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Theory]
    [InlineData(PaletteKind.LightNormal)]
    [InlineData(PaletteKind.LightHigh)]
    [InlineData(PaletteKind.DarkNormal)]
    [InlineData(PaletteKind.DarkHigh)]
    public void EveryKeyFigure_HasItsOwnReadableColorInEveryPalette(PaletteKind palette)
    {
        var colors = MetricColors.For(palette);
        var background = palette is PaletteKind.LightNormal or PaletteKind.LightHigh ? RgbColor.White : RgbColor.Parse("#121212");
        var minimum = palette is PaletteKind.LightHigh or PaletteKind.DarkHigh ? 4.5 : 3.0;

        Assert.Equal(Enum.GetValues<MetricKind>().Order(), colors.Keys.Order());
        Assert.Equal(colors.Count, colors.Values.Distinct().Count());
        Assert.All(colors.Values, c => Assert.True(ColorContrastHelper.ContrastRatio(c, background) >= minimum, $"{c} on {palette}"));
    }

    [Fact]
    public async Task SelectingASecondFigure_OverlaysBothCurvesWithTheirColorsAndLegend()
    {
        var viewModel = await LoadedAsync(new(Today, MetricKind.Calls, 3), new(Today, MetricKind.Places, 1));

        viewModel.Metrics.Single(m => m.Kind == MetricKind.Calls).ToggleCommand.Execute(null);

        Assert.Equal([MetricKind.Activity, MetricKind.Calls], viewModel.SelectedMetrics);
        Assert.Equal([MetricColors.Key(MetricKind.Activity), MetricColors.Key(MetricKind.Calls)], viewModel.ChartSeries.Select(s => s.ColorKey));
        Assert.Equal([AppResources.MetricActivity, AppResources.MetricCalls], viewModel.Legend.Select(l => l.Title));
    }

    [Fact]
    public async Task TheLastSelectedFigure_CannotBeSwitchedOff()
    {
        var viewModel = await LoadedAsync(new MetricSample(Today, MetricKind.Calls, 3));

        viewModel.Metrics.Single(m => m.Kind == MetricKind.Activity).ToggleCommand.Execute(null);

        Assert.Equal([MetricKind.Activity], viewModel.SelectedMetrics);
    }

    [Fact]
    public async Task FiguresOfTwoUnits_UseTwoAxesWithTheirOwnValues()
    {
        var viewModel = await LoadedAsync(new(Today, MetricKind.Calls, 4), new(Today.AddDays(-1), MetricKind.Calls, 2));
        viewModel.Metrics.Single(m => m.Kind == MetricKind.Calls).ToggleCommand.Execute(null);

        Assert.Equal(AppResources.MetricUnitPercent, viewModel.LeftAxis.Unit);
        Assert.Equal(100, viewModel.LeftAxis.Maximum);
        Assert.Equal(AppResources.MetricUnitCount, viewModel.RightAxis!.Unit);
        Assert.Null(viewModel.RightAxis.Maximum);
        var calls = viewModel.ChartSeries.Single(s => s.ColorKey == MetricColors.Key(MetricKind.Calls));
        Assert.True(calls.UsesRightAxis);
        Assert.Equal(4, calls.Values[^1]);
        Assert.Equal(2, calls.Values[^2]);
    }

    [Fact]
    public async Task ASingleCountFigure_HasOnlyALeftAxisWithItsOwnScale()
    {
        var viewModel = await LoadedAsync(new MetricSample(Today, MetricKind.Calls, 4));
        viewModel.Metrics.Single(m => m.Kind == MetricKind.Calls).ToggleCommand.Execute(null);
        viewModel.Metrics.Single(m => m.Kind == MetricKind.Activity).ToggleCommand.Execute(null);

        Assert.Equal(AppResources.MetricUnitCount, viewModel.LeftAxis.Unit);
        Assert.Null(viewModel.LeftAxis.Maximum);
        Assert.Null(viewModel.RightAxis);
        Assert.False(viewModel.ChartSeries.Single().UsesRightAxis);
        Assert.Equal(4, viewModel.ChartSeries.Single().Values[^1]);
    }

    private static async Task<AdminDashboardViewModel> LoadedAsync(params MetricSample[] samples)
    {
        var viewModel = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub(samples), new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }
}
