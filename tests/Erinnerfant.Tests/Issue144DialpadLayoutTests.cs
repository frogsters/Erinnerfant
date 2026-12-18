using System.Xml.Linq;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Tests;

/// <summary>The dialpad of the phone page keeps the number and the suggestions visible at every text size (issue #144).</summary>
public sealed class Issue144DialpadLayoutTests
{
    private static readonly XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";

    /// <summary>Spacing between the rows at the five text size tiers XS, S, M, L and XL.</summary>
    public static TheoryData<double, double> Tiers() => new()
    {
        { 12, 0.75 },
        { 14, 0.85 },
        { 16, 1.0 },
        { 19, 1.2 },
        { 22, 1.4 }
    };

    [Theory]
    [MemberData(nameof(Tiers))]
    public void OnTheS22Ultra_TheTopKeepsItsRoom_AndTheKeysStayLarge(double spacing, double scale)
    {
        // Measured from the screenshot: about 510 dp remain for the dialpad.
        var layout = DialpadLayoutMetrics.Calculate(510, spacing, scale);

        // At XL the preferred room does not fit beside the smallest keys; the top still keeps room for the number and part of a suggestion.
        var expectedTop = Math.Min(DialpadLayoutMetrics.PreferredTopHeight * scale, 150);
        Assert.True(layout.TopMinimumHeight >= expectedTop - 1, $"Top {layout.TopMinimumHeight} < {expectedTop} at scale {scale}.");
        Assert.InRange(layout.KeyHeight, DialpadLayoutMetrics.MinimumKeyHeight, DialpadLayoutMetrics.PreferredKeyHeight);
        AssertFits(510, spacing, layout);
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void OnASmallScreen_TheKeysNeverDropBelowTheTouchTarget(double spacing, double scale)
    {
        foreach (var height in new[] { 300.0, 340, 380, 420, 460, 600, 800 })
        {
            var layout = DialpadLayoutMetrics.Calculate(height, spacing, scale);

            Assert.InRange(layout.KeyHeight, DialpadLayoutMetrics.MinimumKeyHeight, DialpadLayoutMetrics.PreferredKeyHeight);
            Assert.True(layout.TopMinimumHeight >= 0);
        }
    }

    [Fact]
    public void WithPlentyOfRoom_TheKeysKeepTheirFullSize()
    {
        var layout = DialpadLayoutMetrics.Calculate(900, 16, 1);

        Assert.Equal(DialpadLayoutMetrics.PreferredKeyHeight, layout.KeyHeight);
        Assert.Equal(DialpadLayoutMetrics.PreferredTopHeight, layout.TopMinimumHeight);
    }

    [Fact]
    public void WithoutAHeightYet_TheKeysKeepTheirFullSize()
    {
        var layout = DialpadLayoutMetrics.Calculate(0, 16, 1);

        Assert.Equal(DialpadLayoutMetrics.PreferredKeyHeight, layout.KeyHeight);
    }

    [Fact]
    public void ThePhonePage_FitsItsKeysToTheAvailableHeight_AndShowsTheNumberAboveTheSuggestions()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "PhonePage.xaml"));
        var dialpad = page.Descendants(Maui + "Grid").Single(g => (string?)g.Attribute("Grid.Row") == "4" && (string?)g.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "DialpadGrid");

        Assert.Equal("OnDialpadSizeChanged", (string?)dialpad.Attribute("SizeChanged"));

        var top = dialpad.Elements(Maui + "Grid").Single(g => g.Attribute("Grid.Row") is null);
        var number = top.Descendants().First(e => ((string?)e.Attribute("Text"))?.Contains("DisplayNumber", StringComparison.Ordinal) == true && e.Name.LocalName == "Label" && e.Attribute("FontAttributes") is not null);
        var suggestions = top.Descendants(Maui + "VerticalStackLayout").Single(s => s.Attribute("BindableLayout.ItemsSource") is not null);
        Assert.True(number.Ancestors(Maui + "ScrollView").All(s => !top.Descendants().Contains(s)), "The number must not scroll away.");
        Assert.Contains(suggestions.Ancestors(), a => a.Name.LocalName == "ScrollView");

        var keys = dialpad.Elements(Maui + "Grid").Single(g => (string?)g.Attribute("Grid.Row") == "1").Elements(Maui + "Button").ToList();
        Assert.Equal(15, keys.Count);
        Assert.All(keys, k => Assert.StartsWith("{StaticResource Dialpad", (string)k.Attribute("Style")!));
    }

    private static void AssertFits(double height, double spacing, DialpadLayout layout) =>
        Assert.True(
            layout.TopMinimumHeight + spacing + DialpadLayoutMetrics.GetKeypadHeight(layout.KeyHeight, spacing) <= height + 0.01,
            $"Top {layout.TopMinimumHeight} and keys {layout.KeyHeight} do not fit into {height}.");
}
