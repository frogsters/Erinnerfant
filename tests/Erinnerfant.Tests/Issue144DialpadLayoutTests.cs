using System.Xml.Linq;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Tests;

/// <summary>The dialled number of the phone page is fully visible at every text size and on small screens (issue #144).</summary>
public sealed class Issue144DialpadLayoutTests
{
    private static readonly XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    /// <summary>Row spacing and number font size (<c>FontSizeHeadline</c>) at the tiers XS, S, M, L and XL.</summary>
    public static TheoryData<double, double> Tiers() => new()
    {
        { 12, 23 },
        { 14, 26 },
        { 16, 30 },
        { 19, 36 },
        { 22, 42 }
    };

    [Theory]
    [MemberData(nameof(Tiers))]
    public void TheNumberRow_KeepsAFullLine_AtEveryTier_AndOnSmallScreens(double spacing, double fontSize)
    {
        foreach (var height in new[] { 800.0, 600, 520, 460, 400, 340 })
        {
            var layout = DialpadLayoutMetrics.Calculate(height, spacing, fontSize);

            Assert.Equal(DialpadLayoutMetrics.GetNumberRowHeight(fontSize), layout.NumberRowHeight);
            Assert.True(layout.NumberRowHeight >= fontSize * 1.4, $"Number row {layout.NumberRowHeight} is shorter than one line of {fontSize}.");

            var used = layout.NumberRowHeight + 2 * spacing + DialpadLayoutMetrics.GetKeypadHeight(layout.KeyHeight, layout.KeySpacing) + layout.ExtrasHeight;
            Assert.True(used <= height + 0.01, $"Layout needs {used} of {height} at font {fontSize}.");
            Assert.True(
                layout.NumberRowHeight + 2 * spacing + DialpadLayoutMetrics.GetKeypadHeight(layout.KeyHeight, layout.KeySpacing) <= height + 0.01,
                $"Number and keys do not fit into {height} at font {fontSize}.");
        }
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void OnSmallScreensOf520And600_TheKeysKeepTheTouchTarget(double spacing, double fontSize)
    {
        foreach (var height in new[] { 600.0, 520 })
        {
            var layout = DialpadLayoutMetrics.Calculate(height, spacing, fontSize);
            Assert.InRange(layout.KeyHeight, DialpadLayoutMetrics.MinimumKeyHeight, DialpadLayoutMetrics.PreferredKeyHeight);
        }
    }

    [Theory]
    [MemberData(nameof(Tiers))]
    public void WhenRoomIsShort_TheExtrasGiveWayBeforeTheKeysAndTheNumber(double spacing, double fontSize)
    {
        var roomy = DialpadLayoutMetrics.Calculate(800, spacing, fontSize);
        var tight = DialpadLayoutMetrics.Calculate(400, spacing, fontSize);

        Assert.True(roomy.ShowAllContacts);
        Assert.True(tight.ExtrasHeight <= roomy.ExtrasHeight);
        Assert.Equal(roomy.NumberRowHeight, tight.NumberRowHeight);
    }

    [Fact]
    public void WithPlentyOfRoom_TheKeysKeepTheirFullSize()
    {
        var layout = DialpadLayoutMetrics.Calculate(900, 16, 30);

        Assert.Equal(DialpadLayoutMetrics.PreferredKeyHeight, layout.KeyHeight);
        Assert.True(layout.ShowAllContacts);
        Assert.True(layout.ShowSuggestions);
    }

    [Fact]
    public void WithoutAHeightYet_TheKeysKeepTheirFullSize()
    {
        var layout = DialpadLayoutMetrics.Calculate(0, 16, 30);

        Assert.Equal(DialpadLayoutMetrics.PreferredKeyHeight, layout.KeyHeight);
    }

    [Theory]
    [InlineData("0664 1234567", 328, 42)]
    [InlineData("0664 1234567", 328, 23)]
    public void AShortNumber_KeepsTheFontOfItsTier(string number, double width, double fontSize)
    {
        var fit = DialpadNumberFit.Fit(number, width, fontSize);

        Assert.Equal(fontSize, fit.FontSize);
        Assert.False(fit.TruncateStart);
    }

    [Fact]
    public void ALongNumber_ShrinksToFitOneLine()
    {
        var fit = DialpadNumberFit.Fit("+43 664 1234567 890", 280, 42);

        Assert.InRange(fit.FontSize, DialpadNumberFit.MinimumFontSize, 41);
        Assert.False(fit.TruncateStart);
    }

    [Fact]
    public void AVeryLongNumber_ShrinksToTheMinimum_AndThenCutsOffItsStart()
    {
        var fit = DialpadNumberFit.Fit(new string('0', 40), 240, 42);

        Assert.Equal(DialpadNumberFit.MinimumFontSize, fit.FontSize);
        Assert.True(fit.TruncateStart);
    }

    [Fact]
    public void ThePhonePage_GivesTheNumberItsOwnRowOutsideAnyScrollView()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "PhonePage.xaml"));
        var number = page.Descendants(Maui + "Label").Single(l => (string?)l.Attribute(Xaml + "Name") == "NumberLabel");

        Assert.Equal("1", (string?)number.Attribute("MaxLines"));
        Assert.DoesNotContain(number.Ancestors(), a => a.Name.LocalName == "ScrollView");

        var numberRow = number.Ancestors(Maui + "Grid").First(g => (string?)g.Attribute(Xaml + "Name") == "NumberRow");
        Assert.Null(numberRow.Attribute("Grid.Row"));
        Assert.Null(numberRow.Attribute("IsVisible"));

        var dialpad = numberRow.Parent!;
        Assert.Equal("Auto,*,Auto", (string?)dialpad.Attribute("RowDefinitions"));
        Assert.Equal("OnDialpadSizeChanged", (string?)dialpad.Attribute("SizeChanged"));

        var keys = dialpad.Elements(Maui + "Grid").Single(g => (string?)g.Attribute(Xaml + "Name") == "KeypadGrid").Elements(Maui + "Button").ToList();
        Assert.Equal(15, keys.Count);
        Assert.All(keys, k => Assert.StartsWith("{StaticResource Dialpad", (string)k.Attribute("Style")!));
    }
}
