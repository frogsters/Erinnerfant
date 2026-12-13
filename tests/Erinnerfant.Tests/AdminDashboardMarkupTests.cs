using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the layout of the admin key figure dashboard (issue #32).</summary>
public class AdminDashboardMarkupTests
{
    private const string Page = "Views/AdminDashboardPage.xaml";

    [Fact]
    public void PeriodSelector_SitsAsCompactChipsDirectlyAboveTheCurve()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Page)).Root!;
        var selector = Assert.Single(root.Descendants(), e => e.Name.LocalName == "FlexLayout" && e.Attribute("BindableLayout.ItemsSource")?.Value == "{Binding RangeGroup.Options}");
        var chart = Assert.Single(root.Descendants(), e => e.Name.LocalName == "MetricLineChartView");

        Assert.Equal("Row", (string?)selector.Attribute("Direction"));
        Assert.Equal("Wrap", (string?)selector.Attribute("Wrap"));
        Assert.Equal("{Binding RangeGroup.Options}", (string?)selector.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{StaticResource MetricChipTemplate}", (string?)selector.Attribute("BindableLayout.ItemTemplate"));
        Assert.Same(chart.Parent, selector.Parent);
        Assert.Same(chart, selector.ElementsAfterSelf().First());
    }

    [Fact]
    public void KeyFigures_AreMultiSelectColorChipsWithALegendBelowTheCurve()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Page)).Root!;
        var metrics = Assert.Single(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Metrics}");
        var chart = Assert.Single(root.Descendants(), e => e.Name.LocalName == "MetricLineChartView");

        Assert.Equal("{StaticResource MetricToggleChipTemplate}", (string?)metrics.Attribute("BindableLayout.ItemTemplate"));
        Assert.Equal("{Binding ChartSeries}", (string?)chart.Attribute("Series"));
        Assert.Contains(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Legend}");
    }

    [Fact]
    public void PeriodSelector_IsNotAlsoListedBelowTheCurve()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Page)).Root!;

        Assert.Single(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding RangeGroup.Options}");
    }

    [Fact]
    public void PeriodSegments_ShareTheRowEquallyAndKeepATapTargetAndTheFullNameForScreenReaders()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var template = Assert.Single(root.Descendants(), e => e.Name.LocalName == "DataTemplate" && e.Attributes().Any(a => a.Name.LocalName == "Key" && a.Value == "ChoiceSegmentTemplate"));
        var segment = Assert.Single(template.Elements(), e => e.Name.LocalName == "Border");

        Assert.Equal("1", (string?)segment.Attribute("FlexLayout.Grow"));
        Assert.Equal("0", (string?)segment.Attribute("FlexLayout.Basis"));
        Assert.Equal("{Binding AccessibleName}", (string?)segment.Attribute("SemanticProperties.Description"));
        Assert.Contains(segment.Descendants(), e => (string?)e.Attribute("Text") == "{Binding ShortTitle}");
    }

    [Fact]
    public void TheAgeDistributionOfTheRounds_IsNotShownAnymore()
    {
        // Issue #94: the rounds per age group are not shown, only the comparison with the expectation of the age group.
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(Page));

        Assert.DoesNotContain("Distribution", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Unknown", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(typeof(Erinnerfant.Services.Metrics.IAdminMetricsService).GetMethods(), m => m.Name.Contains("Distribution", StringComparison.Ordinal));
        Assert.DoesNotContain(typeof(Erinnerfant.ViewModels.AdminDashboardAgeGroupItem).GetProperties(), p => p.Name.Contains("Count", StringComparison.Ordinal) || p.Name.Contains("Rounds", StringComparison.Ordinal));
    }

    [Fact]
    public void TheWindowChips_UseTheSingleSelectMetricChipStyleAndTheChartHasTwoAxes()
    {
        // Issue #94: 30 / 90 / 365 days as one chip each, and one axis per unit.
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Page)).Root!;
        var window = Assert.Single(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding WindowGroup.Options}");
        var chart = Assert.Single(root.Descendants(), e => e.Name.LocalName == "MetricLineChartView");

        Assert.Equal("{StaticResource MetricChipTemplate}", (string?)window.Attribute("BindableLayout.ItemTemplate"));
        Assert.Equal("{Binding LeftAxis}", (string?)chart.Attribute("LeftAxis"));
        Assert.Equal("{Binding RightAxis}", (string?)chart.Attribute("RightAxis"));
        Assert.Null(chart.Attribute("Maximum"));
    }

    [Fact]
    public void ADisabledFigureChip_IsDimmed()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var template = Assert.Single(root.Descendants(), e => e.Name.LocalName == "DataTemplate" && e.Attributes().Any(a => a.Name.LocalName == "Key" && a.Value == "MetricToggleChipTemplate"));

        Assert.Contains(template.Descendants(), e => e.Name.LocalName == "DataTrigger" && (string?)e.Attribute("Binding") == "{Binding IsEnabled}" && (string?)e.Attribute("Value") == "False");
    }
}
