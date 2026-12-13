using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the calm labels of the contact and app tiles (issue #62): smaller, regular, tightly spaced and never broken inside a word.</summary>
public class Issue62TileLabelTypographyTests
{
    private const string NameBinding = "{Binding Name, Converter={StaticResource TileLabelText}}";

    [Fact]
    public void WidgetTileLabel_IsOneStepSmallerRegularAndTightlySpaced()
    {
        var style = XamlStyles.Find("WidgetTileLabel");

        Assert.Equal("{StaticResource CardTitleLabel}", (string?)style.Attribute("BasedOn"));
        Assert.Equal("{DynamicResource FontSizeBody}", Setter(XamlStyles.Find("CardTitleLabel"), "FontSize"));
        Assert.Equal("{DynamicResource FontSizeSecondary}", Setter(style, "FontSize"));
        Assert.Equal("None", Setter(style, "FontAttributes"));

        var lineHeight = double.Parse(Setter(style, "LineHeight")!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(lineHeight, 1.0, 1.15);
        Assert.True(lineHeight < 1.2, "The tile label must be tighter than the default label line height of 1.2.");

        var fonts = ThemeSizeResources.FontSizes();
        Assert.True(fonts["FontSizeSecondary"] < fonts["FontSizeBody"]);
    }

    [Theory]
    [InlineData("Controls/ContactWidgetTile.xaml")]
    [InlineData("Controls/AppWidgetTile.xaml")]
    public void TileName_UsesTheWidgetTileLabelAndWrapsAtMostTwoLinesWithAnEllipsis(string file)
    {
        var tile = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));
        var name = Assert.Single(tile.Descendants(), e => (string?)e.Attribute("Text") == NameBinding);

        Assert.Equal("{StaticResource WidgetTileLabel}", (string?)name.Attribute("Style"));
        Assert.Equal("2", (string?)name.Attribute("MaxLines"));
        Assert.Equal("TailTruncation", (string?)name.Attribute("LineBreakMode"));
        Assert.Equal("Center", (string?)name.Attribute("HorizontalTextAlignment"));
        Assert.Contains(tile.Descendants(), e => e.Name.LocalName == "TileLabelTextConverter" && (string?)e.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2009/xaml") + "Key") == "TileLabelText");
    }

    [Fact]
    public void AppDrawerAndStartPage_ShareTheSameAppTile()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml"));
        var template = Assert.Single(page.Descendants(), e => (string?)e.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2009/xaml") + "Key") == "AppRowTemplate");

        Assert.Contains(template.Descendants(), e => e.Name.LocalName == "AppWidgetTile");
        Assert.Equal(3, page.Descendants().Count(e => (string?)e.Attribute("BindableLayout.ItemTemplate") == "{StaticResource AppRowTemplate}"));
    }

    [Theory]
    [InlineData("WhatsApp", "W\u2060h\u2060a\u2060t\u2060s\u2060A\u2060p\u2060p")]
    [InlineData("Übersetzer", "Ü\u2060b\u2060e\u2060r\u2060s\u2060e\u2060t\u2060z\u2060e\u2060r")]
    [InlineData("Nachrichten", "N\u2060a\u2060c\u2060h\u2060r\u2060i\u2060c\u2060h\u2060t\u2060e\u2060n")]
    [InlineData("UBS Banking", "U\u2060B\u2060S B\u2060a\u2060n\u2060k\u2060i\u2060n\u2060g")]
    [InlineData("Dr. Maria Muster", "D\u2060r. M\u2060a\u2060r\u2060i\u2060a M\u2060u\u2060s\u2060t\u2060e\u2060r")]
    [InlineData("Anna-Maria", "A\u2060n\u2060n\u2060a-M\u2060a\u2060r\u2060i\u2060a")]
    [InlineData("ÖBB 123", "Ö\u2060B\u2060B 1\u20602\u20603")]
    public void KeepWordsTogether_GluesTheCharactersOfEveryWordButKeepsSpacesAndHyphens(string text, string expected)
    {
        Assert.Equal(expected, TileLabelText.KeepWordsTogether(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    public void KeepWordsTogether_LeavesEmptyAndSingleCharacterTextUnchanged(string? text)
    {
        Assert.Equal(text, TileLabelText.KeepWordsTogether(text));
    }

    [Fact]
    public void KeepWordsTogether_IsIdempotentAndKeepsTheVisibleText()
    {
        var glued = TileLabelText.KeepWordsTogether("Marianne Liboswar")!;

        Assert.Equal(glued, TileLabelText.KeepWordsTogether(glued));
        Assert.Equal("Marianne Liboswar", glued.Replace(TileLabelText.WordJoiner.ToString(), string.Empty));
    }

    [Fact]
    public void KeepWordsTogether_DoesNotSplitCombinedCharacters()
    {
        const string decomposed = "U\u0308bersetzer";
        var glued = TileLabelText.KeepWordsTogether(decomposed)!;

        Assert.StartsWith("U\u0308\u2060b", glued);
    }

    private static string? Setter(XElement style, string property) =>
        (string?)style.Elements().SingleOrDefault(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == property)?.Attribute("Value");
}
