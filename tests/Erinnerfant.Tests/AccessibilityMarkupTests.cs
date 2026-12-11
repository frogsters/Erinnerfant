using System.Globalization;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Audits the XAML of all pages and controls for screen reader semantics and scalable touch targets.</summary>
public class AccessibilityMarkupTests
{
    private const string HeadingLevel = "SemanticProperties.HeadingLevel";
    private const string Description = "SemanticProperties.Description";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    public static TheoryData<string> MarkupFiles => new(
        new[] { "Views", "Controls" }
            .SelectMany(folder => Directory.GetFiles(EdgeToEdgeConfigurationTests.MarkupPath(folder), "*.xaml"))
            .Select(path => Path.GetRelativePath(EdgeToEdgeConfigurationTests.MarkupPath(), path)));

    [Theory]
    [MemberData(nameof(MarkupFiles))]
    public void Headlines_AreAnnouncedAsHeadings(string file)
    {
        var headlines = Elements(file, "Label").Where(e => HasStyle(e, "HeadlineLabel"));

        Assert.All(headlines, label => Assert.Equal("Level1", (string?)label.Attribute(HeadingLevel)));
    }

    [Theory]
    [MemberData(nameof(MarkupFiles))]
    public void IconOnlyButtons_HaveAnAccessibleName(string file)
    {
        var iconButtons = Elements(file, "Button").Where(e => HasStyle(e, "PinIconKeyButton") || HasStyle(e, "IconButton"))
            .Concat(Elements(file, "MicrophoneIconButton"));

        Assert.All(iconButtons, button => Assert.False(string.IsNullOrWhiteSpace((string?)button.Attribute(Description))));
    }

    [Theory]
    [MemberData(nameof(MarkupFiles))]
    public void TappableCards_HaveAnAccessibleName(string file)
    {
        var tappable = Elements(file, "Border")
            .Where(e => e.Descendants().Any(d => d.Name.LocalName == "TapGestureRecognizer" && d.Parent?.Parent == e));

        Assert.All(tappable, border => Assert.False(string.IsNullOrWhiteSpace((string?)border.Attribute(Description))));
    }

    [Theory]
    [InlineData("PrimaryButton")]
    [InlineData("EmergencyButton")]
    [InlineData("PinKeyButton")]
    [InlineData("ListItemBorder")]
    [InlineData("OptionBorder")]
    [InlineData("NavItemBorder")]
    [InlineData("SettingsTileBorder")]
    public void TextTargets_GrowWithTheTextInsteadOfClipping(string style)
    {
        var setters = XamlStyles.Find(style).Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);

        Assert.False(setters.ContainsKey("HeightRequest"), $"{style} fixes its height and would clip large text.");
        Assert.True(setters.ContainsKey("MinimumHeightRequest"), $"{style} needs a minimum touch target height.");
    }

    [Fact]
    public void IconButtons_KeepATouchTargetOfAtLeast48InBothDirections()
    {
        var setters = XamlStyles.Find("IconButton").Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);

        Assert.False(setters.ContainsKey("HeightRequest"));
        Assert.False(setters.ContainsKey("WidthRequest"));
        Assert.Equal("{StaticResource ButtonMinHeight}", setters["MinimumHeightRequest"]);
        Assert.Equal("{StaticResource ButtonMinHeight}", setters["MinimumWidthRequest"]);
    }

    [Fact]
    public void SettingsTiles_KeepATouchTargetOfAtLeast48()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var minHeight = styles.Elements().Single(e => (string?)e.Attribute(X + "Key") == "SettingsTileMinHeight");

        Assert.True(double.Parse(minHeight.Value, CultureInfo.InvariantCulture) >= 48);
        Assert.Equal("{StaticResource SettingsTileMinHeight}", XamlStyles.Find("SettingsTileBorder").Elements()
            .Single(e => (string?)e.Attribute("Property") == "MinimumHeightRequest").Attribute("Value")!.Value);
    }

    private static IEnumerable<XElement> Elements(string file, string name) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().Where(e => e.Name.LocalName == name);

    private static bool HasStyle(XElement element, string style) =>
        (string?)element.Attribute("Style") == $"{{StaticResource {style}}}";
}
