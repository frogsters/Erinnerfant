using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the two-column proactive card of issue #24.</summary>
public class ProactiveCardMarkupTests
{
    private const string Control = "Controls/ProactiveCardView.xaml";

    private static List<XElement> Elements() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Control)).Root!.Descendants().ToList();

    [Fact]
    public void Card_UsesTheSharedWidgetCardWithAConstantHeight()
    {
        var card = Assert.Single(Elements(), e => e.Name.LocalName == "InteractiveWidgetCard");

        Assert.Equal("{x:Static theming:CardTypography.CardHeight}", (string?)card.Attribute("HeightRequest"));
        Assert.Equal("{Binding RunPrimaryCommand}", (string?)card.Attribute("PrimaryCommand"));
        Assert.Equal("{Binding SecondaryCommand}", (string?)card.Attribute("SecondaryCommand"));
        Assert.Equal("{Binding AccessibleText}", (string?)card.Attribute("Description"));
        Assert.Null(card.Attribute("PreviousCommand"));
        Assert.Null(card.Attribute("NextCommand"));
    }

    [Fact]
    public void Text_IsABoldOneLineTitleAndExactlyTwoLinesWithEllipsis()
    {
        var labels = Elements().Where(e => e.Name.LocalName == "Label").ToList();
        var title = Assert.Single(labels, e => (string?)e.Attribute("Text") == "{Binding Title}");
        var text = Assert.Single(labels, e => (string?)e.Attribute("Text") == "{Binding ShortText}");

        Assert.Equal("1", (string?)title.Attribute("MaxLines"));
        Assert.Equal("2", (string?)text.Attribute("MaxLines"));
        Assert.Equal("TailTruncation", (string?)title.Attribute("LineBreakMode"));
        Assert.Equal("TailTruncation", (string?)text.Attribute("LineBreakMode"));
        Assert.Equal("Bold", Setters("ProactiveCardTitleLabel")["FontAttributes"]);
    }

    [Fact]
    public void LeftColumn_ShowsPhotoInitialsOrIconInARoundAvatar()
    {
        var elements = Elements();
        var avatar = Assert.Single(elements, e => (string?)e.Attribute("Style") == "{StaticResource ProactiveCardAvatarBorder}");

        Assert.Equal("0", (string?)avatar.Parent?.Attribute("Grid.Column") ?? "0");
        Assert.Contains(avatar.Descendants(), e => e.Name.LocalName == "Image" && (string?)e.Attribute("IsVisible") == "{Binding HasPhoto}");
        Assert.Contains(avatar.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Initials}");
        Assert.Contains(avatar.Descendants(), e => (string?)e.Attribute("Text") == "{Binding IconGlyph}");
        Assert.Equal("Ellipse", Setters("ProactiveCardAvatarBorder")["StrokeShape"]);
    }

    [Theory]
    [InlineData("ProactiveCardTitleLabel", "FontSizeBody")]
    [InlineData("ProactiveCardTextLabel", "FontSizeSecondary")]
    [InlineData("ProactiveCardInitialsLabel", "FontSizeSubheadline")]
    [InlineData("ProactiveCardIconLabel", "FontSizeIcon")]
    public void CardFonts_UseTheCappedSizesWithoutPlatformScaling(string style, string fontSizeKey)
    {
        var setters = Setters(style);

        Assert.Equal($"{{DynamicResource {CardTypography.GetKey(fontSizeKey)}}}", setters["FontSize"]);
        Assert.Equal("False", setters["FontAutoScalingEnabled"]);
        Assert.Contains(fontSizeKey, ThemeSizeResources.FontSizes().Keys);
    }

    [Fact]
    public void Avatar_HasTheFixedAvatarSize()
    {
        var setters = Setters("ProactiveCardAvatarBorder");

        Assert.Equal("{x:Static theming:CardTypography.AvatarSize}", setters["WidthRequest"]);
        Assert.Equal("{x:Static theming:CardTypography.AvatarSize}", setters["HeightRequest"]);
    }

    private static Dictionary<string, string> Setters(string style) =>
        XamlStyles.Find(style).Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);
}
