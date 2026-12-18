using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the task card of the tasks page, a light card in the style of the list widgets (issue #110).</summary>
public class ProactiveCardMarkupTests
{
    private const string Control = "Controls/ProactiveCardView.xaml";

    private static List<XElement> Elements() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Control)).Root!.Descendants().ToList();

    [Fact]
    public void Card_IsALightTileLikeTheListWidgetsWithTapAndLongPress()
    {
        var elements = Elements();
        var card = Assert.Single(elements, e => e.Name.LocalName == "Border" && e.Parent?.Name.LocalName == "TaskSwipeHost.CardContent");
        var press = Assert.Single(elements, e => e.Name.LocalName == "PressBehavior");
        var more = Assert.Single(elements, e => e.Name.LocalName == "MoreActionsButton");

        Assert.Equal("{StaticResource DashboardTileBorder}", (string?)card.Attribute("Style"));
        Assert.Equal("{Binding AccessibleText}", (string?)card.Attribute("SemanticProperties.Description"));
        Assert.Equal("{Binding AccessibleHint}", (string?)card.Attribute("SemanticProperties.Hint"));
        Assert.Equal("{Binding RunPrimaryCommand}", (string?)press.Attribute("Command"));
        Assert.Equal("{Binding SecondaryCommand}", (string?)press.Attribute("LongPressCommand"));
        Assert.Equal("2", (string?)more.Attribute("Grid.Column"));
        Assert.Equal("{Binding SecondaryCommand}", (string?)more.Attribute("Command"));
        Assert.Equal("{Binding HasSecondaryActions}", (string?)more.Attribute("IsVisible"));
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "InteractiveWidgetCard");
    }

    [Fact]
    public void Text_IsABoldOneLineTitleAndAtMostTwoLinesOfDescription()
    {
        var labels = Elements().Where(e => e.Name.LocalName == "Label").ToList();
        var title = Assert.Single(labels, e => (string?)e.Attribute("Text") == "{Binding Title}");
        var text = Assert.Single(labels, e => (string?)e.Attribute("Text") == "{Binding ShortText}");

        Assert.Equal("{StaticResource CardTitleLabel}", (string?)title.Attribute("Style"));
        Assert.Equal("{StaticResource CardDetailLabel}", (string?)text.Attribute("Style"));
        Assert.Equal("1", (string?)title.Attribute("MaxLines"));
        Assert.Equal("2", (string?)text.Attribute("MaxLines"));
        Assert.Equal("TailTruncation", (string?)title.Attribute("LineBreakMode"));
        Assert.Equal("TailTruncation", (string?)text.Attribute("LineBreakMode"));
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
    [InlineData("ProactiveCardInitialsLabel", "FontSizeSubheadline")]
    [InlineData("ProactiveCardIconLabel", "FontSizeIcon")]
    public void AvatarFonts_UseTheCappedSizesWithoutPlatformScaling(string style, string fontSizeKey)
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
