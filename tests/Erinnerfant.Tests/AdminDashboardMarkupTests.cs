using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the layout of the admin key figure dashboard (issue #32).</summary>
public class AdminDashboardMarkupTests
{
    private const string Page = "Views/AdminDashboardPage.xaml";

    [Fact]
    public void PeriodSelector_SitsInOneRowDirectlyAboveTheCurve()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Page)).Root!;
        var selector = Assert.Single(root.Descendants(), e => e.Name.LocalName == "FlexLayout");
        var chart = Assert.Single(root.Descendants(), e => e.Name.LocalName == "MetricLineChartView");

        Assert.Equal("Row", (string?)selector.Attribute("Direction"));
        Assert.Equal("NoWrap", (string?)selector.Attribute("Wrap"));
        Assert.Equal("{Binding RangeGroup.Options}", (string?)selector.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{StaticResource ChoiceSegmentTemplate}", (string?)selector.Attribute("BindableLayout.ItemTemplate"));
        Assert.Same(chart.Parent, selector.Parent);
        Assert.Same(chart, selector.ElementsAfterSelf().First());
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
        var segment = Assert.Single(root.Descendants(), e => e.Name.LocalName == "Border" && (string?)e.Attribute("FlexLayout.Grow") is not null);

        Assert.Equal("1", (string?)segment.Attribute("FlexLayout.Grow"));
        Assert.Equal("0", (string?)segment.Attribute("FlexLayout.Basis"));
        Assert.Equal("{Binding AccessibleName}", (string?)segment.Attribute("SemanticProperties.Description"));
        Assert.Contains(segment.Descendants(), e => (string?)e.Attribute("Text") == "{Binding ShortTitle}");
    }
}
