using System.Globalization;
using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the shared widget card of the unified interaction pattern (issues #24 and #25).</summary>
public class InteractiveWidgetCardMarkupTests
{
    private const string Control = "Controls/InteractiveWidgetCard.xaml";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static readonly Lazy<XElement> RootGrid = new(() =>
        TemplateElement().Elements().Single(e => e.Name.LocalName == "Grid"));

    [Fact]
    public void Template_IsAssignedToContentNotToTheCardContentProperty()
    {
        // Regression of the 1.7 black screen: with CardContent as content property, an implicit root child became
        // the card content and was placed inside its own Body, a parent cycle that hung the UI thread on start.
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Control)).Root!;

        Assert.All(root.Elements(), e => Assert.Contains('.', e.Name.LocalName));
        Assert.Contains(TemplateElement().Descendants(), e => (string?)e.Attribute(X + "Name") == "Body");
    }

    private static XElement TemplateElement() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(Control)).Root!.Elements()
            .Single(e => e.Name.LocalName == "ContentView.Content");

    [Fact]
    public void Card_HandlesTapLongPressAndBothSwipes()
    {
        var gestures = Named("Card").Elements().Single(e => e.Name.LocalName == "Border.GestureRecognizers").Elements().ToList();

        Assert.Contains(gestures, g => g.Name.LocalName == "TapGestureRecognizer");
        Assert.Contains(gestures, g => g.Name.LocalName == "PointerGestureRecognizer" && g.Attribute("PointerPressed") is not null && g.Attribute("PointerReleased") is not null);
        Assert.Equal(new[] { "Left", "Right" }, gestures.Where(g => g.Name.LocalName == "SwipeGestureRecognizer").Select(g => (string?)g.Attribute("Direction")));
        Assert.NotNull(Named("Card").Attribute("SemanticProperties.Description"));
    }

    [Fact]
    public void OverlayButton_IsFixedBottomRightOutsideTheSwipedCard()
    {
        var root = Root();
        var overlay = Named("OverlayButton");

        Assert.Same(root, overlay.Parent);
        Assert.DoesNotContain(Named("Card").Descendants(), e => (string?)e.Attribute(X + "Name") == "OverlayButton");
        Assert.Equal("End", (string?)overlay.Attribute("HorizontalOptions"));
        Assert.Equal("End", (string?)overlay.Attribute("VerticalOptions"));
        Assert.Null(overlay.Attribute("TranslationX"));
        Assert.Equal("False", (string?)overlay.Attribute("IsVisible"));
        Assert.False(string.IsNullOrWhiteSpace((string?)overlay.Attribute("SemanticProperties.Description")));
    }

    [Fact]
    public void OverlayButton_IsSmallRoundAndHighContrastWithAFullTouchTarget()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        double Size(string key) => double.Parse(styles.Elements().Single(e => (string?)e.Attribute(X + "Key") == key).Value, CultureInfo.InvariantCulture);

        var button = Setters("WidgetOverlayButtonBorder");
        Assert.True(Size("WidgetOverlayButtonSize") <= 36, "The three-dot button is deliberately small.");
        Assert.True(Size("WidgetOverlayTouchSize") >= 48);
        Assert.Equal($"RoundRectangle {Size("WidgetOverlayButtonSize") / 2}", button["StrokeShape"]);
        Assert.Equal("{DynamicResource TextPrimary}", button["BackgroundColor"]);
        Assert.Equal("{DynamicResource Surface}", Setters("WidgetOverlayIconLabel")["TextColor"]);
        Assert.Contains(new ContrastPair(ThemeColorKeys.Surface, ThemeColorKeys.TextPrimary), PaletteContrastRules.TextPairs);
    }

    [Fact]
    public void Body_KeepsTheTextClearOfTheOverlayButton()
    {
        var spacer = Named("OverlaySpacer");

        Assert.Equal("1", (string?)spacer.Attribute("Grid.Column"));
        Assert.Equal("{StaticResource WidgetOverlayButtonSize}", (string?)spacer.Attribute("WidthRequest"));
        Assert.Equal("*,Auto", (string?)spacer.Parent!.Attribute("ColumnDefinitions"));
    }

    [Theory]
    [InlineData("PreviousArrow", "Start")]
    [InlineData("NextArrow", "End")]
    public void EdgeArrows_AreSemiTransparentAndHiddenUntilUsed(string name, string side)
    {
        var arrow = Named(name);
        var style = Setters("WidgetArrowButton");

        Assert.Same(Root(), arrow.Parent);
        Assert.Equal(side, (string?)arrow.Attribute("HorizontalOptions"));
        Assert.Equal("{StaticResource WidgetArrowButton}", (string?)arrow.Attribute("Style"));
        Assert.InRange(double.Parse(style["Opacity"], CultureInfo.InvariantCulture), 0.3, 0.95);
        Assert.Equal("False", style["IsVisible"]);
        Assert.NotNull(arrow.Attribute("SemanticProperties.Description"));
    }

    private static XElement Root() => RootGrid.Value;

    private static XElement Named(string name) => Root().Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

    private static Dictionary<string, string> Setters(string style) =>
        XamlStyles.Find(style).Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);
}
