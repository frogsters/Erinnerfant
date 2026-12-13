using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the calm start page (dashboard) of issues #25, #29 and #60 with its Today panel.</summary>
public class DashboardMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void StartPage_ShowsTheTodayPanelFlushAtTheTopOfTheContentBeforeTheOtherWidgets()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var help = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");
        var scroll = elements.FindIndex(e => e.Name.LocalName == "ScrollView");
        var panel = elements.IndexOf(Panel(elements));
        var notices = elements.FindIndex(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "NoticeStack");
        var contacts = elements.FindIndex(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "ContactsSection");

        Assert.True(help >= 0 && help < scroll && scroll < panel && panel < notices && notices < contacts);
    }

    [Fact]
    public void TodayPanel_RunsEdgeToEdgeOutsideThePaddedPageLayout()
    {
        var panel = Panel();

        Assert.Equal("{Binding TodayCard}", (string?)panel.Attribute("BindingContext"));
        Assert.Null(panel.Attribute("Margin"));
        Assert.Equal("ScrollView", panel.Parent!.Parent!.Name.LocalName);
        Assert.Equal("0", (string?)panel.Parent.Attribute("Spacing"));
        Assert.Null(panel.Parent.Attribute("Padding"));
        Assert.Equal("{StaticResource PageLayout}", (string?)panel.ElementsAfterSelf().First().Attribute("Style"));
        Assert.DoesNotContain(panel.Ancestors(), a => a.Name.LocalName is "Border" or "InteractiveWidgetCard");
    }

    [Fact]
    public void TodayPanelView_IsAFramelessStripWithTheSummaryAndTwoButtonsInOneRow()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/TodayPanelView.xaml")).Descendants().ToList();
        var buttons = elements.Where(e => e.Name.LocalName == "Button").ToList();
        var panel = Assert.Single(elements, e => (string?)e.Attribute("Style") == "{StaticResource TodayPanel}");
        var row = buttons[0].Parent!;

        Assert.DoesNotContain(elements, e => e.Name.LocalName is "Border" or "Frame");
        Assert.Contains(elements, e => (string?)e.Attribute("Text") == "{Binding SummaryText}" && (string?)e.Attribute("Style") == "{StaticResource TodaySummaryLabel}");
        Assert.Equal("{Binding IsAvailable}", (string?)panel.Attribute("IsVisible"));
        Assert.Equal(2, buttons.Count);
        Assert.Same(row, buttons[1].Parent);
        Assert.Equal("*,*", (string?)row.Attribute("ColumnDefinitions"));
    }

    [Fact]
    public void TodayPanelView_OffersNoteAsFilledAndDiaryAsOutlinedButtonWithTheirOwnCommands()
    {
        var buttons = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/TodayPanelView.xaml")).Descendants().Where(e => e.Name.LocalName == "Button").ToList();
        var note = buttons[0];
        var diary = buttons[1];

        Assert.Null(note.Attribute("Style"));
        Assert.Equal("{x:Static strings:AppResources.TodayPanelNoteButton}", (string?)note.Attribute("Text"));
        Assert.Equal("{Binding OpenNoteCommand}", (string?)note.Attribute("Command"));
        Assert.Equal("{Binding IsNoteAvailable}", (string?)note.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.TodayPanelNoteDescription}", (string?)note.Attribute("SemanticProperties.Description"));

        Assert.Equal("{StaticResource SecondaryButton}", (string?)diary.Attribute("Style"));
        Assert.Equal("{x:Static strings:AppResources.TodayPanelDiaryButton}", (string?)diary.Attribute("Text"));
        Assert.Equal("{Binding OpenDiaryCommand}", (string?)diary.Attribute("Command"));
        Assert.Equal("{Binding IsDiaryAvailable}", (string?)diary.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.TodayPanelDiaryDescription}", (string?)diary.Attribute("SemanticProperties.Description"));
    }

    [Fact]
    public void TodayPanelView_ShowsNeitherADateNorYesterdayAndUsesResourcesAndThemeStylesOnly()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/TodayPanelView.xaml")).Descendants().ToList();
        var bindings = elements.SelectMany(e => e.Attributes()).Select(a => a.Value).Where(v => v.StartsWith("{Binding ", StringComparison.Ordinal)).ToList();

        Assert.DoesNotContain(bindings, v => v.Contains("Date", StringComparison.Ordinal) || v.Contains("Headline", StringComparison.Ordinal) || v.Contains("Yesterday", StringComparison.Ordinal));
        Assert.DoesNotContain(elements, e => e.Name.LocalName is "SwipeGestureRecognizer" or "PanGestureRecognizer");
        Assert.All(elements.Where(e => e.Attribute("Text") is not null), e => Assert.StartsWith("{", (string?)e.Attribute("Text"), StringComparison.Ordinal));
        Assert.DoesNotContain(elements, e => e.Attributes().Any(a => a.Name.LocalName is "TextColor" or "BackgroundColor" or "FontSize" or "HeightRequest" or "Margin"));
    }

    [Fact]
    public void TodayPanelStyle_HasAFixedHeightAndNoCardFrame()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Descendants().ToList();
        var key = XNamespace.Get("http://schemas.microsoft.com/winfx/2009/xaml") + "Key";
        var panel = Assert.Single(styles, e => e.Name.LocalName == "Style" && (string?)e.Attribute(key) == "TodayPanel");
        var summary = Assert.Single(styles, e => e.Name.LocalName == "Style" && (string?)e.Attribute(key) == "TodaySummaryLabel");
        string? Setter(XElement style, string name) => style.Elements().Where(e => (string?)e.Attribute("Property") == name).Select(e => (string?)e.Attribute("Value")).SingleOrDefault();

        Assert.Equal("{StaticResource TodayPanelHeight}", Setter(panel, "HeightRequest"));
        Assert.Equal("True", Setter(panel, "IsClippedToBounds"));
        Assert.Equal("{DynamicResource Surface}", Setter(panel, "BackgroundColor"));
        Assert.Null(Setter(panel, "Margin"));
        Assert.Null(Setter(panel, "StrokeThickness"));
        Assert.Null(Setter(panel, "StrokeShape"));
        Assert.Equal("2", Setter(summary, "MaxLines"));
        Assert.Equal("TailTruncation", Setter(summary, "LineBreakMode"));
        Assert.Contains(styles, e => e.Name.LocalName == "Double" && (string?)e.Attribute(key) == "TodayPanelHeight");
    }

    [Fact]
    public void Header_IsTheFullWidthBandInTheHeaderColorContinuingTheTitleBar()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Root!;
        var header = Named(root.Descendants(), "HeaderPanel");

        Assert.Equal("{DynamicResource DashboardHeader}", (string?)header.Attribute("BackgroundColor"));
        Assert.Equal("{DynamicResource DashboardHeader}", (string?)root.Attribute("Shell.BackgroundColor"));
        Assert.Null(header.Attribute("Margin"));
        Assert.Equal("{Binding Header.AccessibleText}", (string?)header.Attribute("SemanticProperties.Description"));
        Assert.DoesNotContain(header.Ancestors(), a => a.Name.LocalName == "ScrollView");
    }

    [Fact]
    public void CompactHeader_ShowsTheDateOnlyAboveTheHints()
    {
        var compact = Named(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), "CompactHeader");

        Assert.Contains(compact.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Header.DateText}"
            && (string?)e.Attribute("IsVisible") == "{Binding Header.ShowsCompactDate}");
        Assert.Contains(compact.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Header.WeatherGlyph}");
    }

    [Theory]
    [InlineData("{Binding Header.ShowWeatherBesideClock}", "{Binding Header.WeatherGlyph}")]
    [InlineData("{Binding Header.ShowWeatherAtRight}", "{Binding Header.WeatherGlyph}")]
    public void ExpandedHeader_ShowsTheWeatherThroughOneFlatCondition(string visibility, string glyph)
    {
        var expanded = Named(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), "ExpandedHeader");

        var host = Assert.Single(expanded.Descendants(), e => (string?)e.Attribute("IsVisible") == visibility);
        Assert.Contains(host.Descendants(), e => (string?)e.Attribute("Text") == glyph);
        Assert.Contains(host.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Header.TemperatureText}");
        Assert.DoesNotContain(host.Descendants(), e => (string?)e.Attribute("IsVisible") is not null);
    }

    [Fact]
    public void Elephant_HasACanvasWithRoomForTheHeartAndTheTrunk()
    {
        var mascot = Named(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), "Mascot");
        var width = double.Parse((string)mascot.Attribute("WidthRequest")!, System.Globalization.CultureInfo.InvariantCulture);
        var height = double.Parse((string)mascot.Attribute("HeightRequest")!, System.Globalization.CultureInfo.InvariantCulture);

        // The canvas is drawn at the scale that fits, so the elephant keeps its size when the margins are included.
        Assert.True(width >= 120 && height >= 108);
    }

    [Fact]
    public void VisitorInvitation_GetsClearanceAboveTheGrassAndAnimalsOnlyWhileVisible()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var clearance = Named(elements, "InvitationClearance");
        var invitation = Assert.Single(elements, e => (string?)e.Attribute("Text") == "{Binding Tamagotchi.InvitationText}");
        var visitors = Named(elements, "Visitors");
        var textArea = clearance.Parent!;

        // The invitation sits in the upper row, the clearance in the row beneath it, and both stay left of the elephant.
        Assert.Equal("Auto,Auto", (string?)textArea.Attribute("RowDefinitions"));
        Assert.Equal("1", (string?)clearance.Attribute("Grid.Row"));
        Assert.Null(invitation.Attribute("Grid.Row"));
        Assert.Same(textArea, invitation.Parent!.Parent);
        Assert.Equal("Start", (string?)invitation.Parent!.Attribute("VerticalOptions"));
        Assert.Null(textArea.Attribute("Grid.ColumnSpan"));
        Assert.Equal("{StaticResource InvitationClearanceHeight}", (string?)clearance.Attribute("HeightRequest"));
        Assert.Equal("{Binding Tamagotchi.ShowInvitation}", (string?)clearance.Attribute("IsVisible"));

        // The animals stay anchored to the bottom of the header, which grows with the clearance.
        Assert.Equal("End", (string?)visitors.Attribute("VerticalOptions"));
        Assert.True(elements.IndexOf(clearance) < elements.IndexOf(visitors));
    }

    [Fact]
    public void AmbientBackground_IsOnlyDrawnInTheNormalView()
    {
        var ambient = Assert.Single(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), e => e.Name.LocalName == "AmbientBackgroundView");

        Assert.Equal("{Binding Appearance.ShowDecorations}", (string?)ambient.Attribute("IsVisible"));
    }

    [Theory]
    [InlineData("ContactsSection")]
    [InlineData("PlacesSection")]
    public void Sections_OpenTheirMenuAnchoredBeneathTheItem(string section)
    {
        var items = Named(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), section).Descendants().ToList();
        var press = Assert.Single(items, e => e.Name.LocalName == "PressBehavior");
        var more = Assert.Single(items, e => (string?)e.Attribute("Command") == "{Binding ToggleMenuCommand}");
        var menu = Assert.Single(items, e => e.Name.LocalName == "AnchoredMenuPanel");

        Assert.Equal("{Binding OpenMenuCommand}", (string?)press.Attribute("LongPressCommand"));
        Assert.Equal("{Binding MoreActionsDescription}", (string?)more.Attribute("Description"));
        Assert.Equal("{Binding IsMenuOpen}", (string?)menu.Attribute("IsOpen"));

        // The menu follows the tapped item directly in the same item template.
        var item = press.Parent!.Parent!;
        Assert.Same(item.Parent, menu.Parent);
        Assert.Same(menu, item.ElementsAfterSelf().First());
    }

    [Fact]
    public void Contacts_AreRoundAvatarsWithoutASurroundingCard()
    {
        var section = Named(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), "ContactsSection");
        var borders = section.DescendantsAndSelf().Where(e => e.Name.LocalName is "Border" or "Frame").ToList();

        var avatar = Assert.Single(borders);
        Assert.Equal("{StaticResource DashboardAvatarBorder}", (string?)avatar.Attribute("Style"));
        Assert.Equal("Ellipse", (string?)XamlStyles.Find("DashboardAvatarBorder").Elements()
            .Single(e => (string?)e.Attribute("Property") == "StrokeShape").Attribute("Value"));
    }

    [Fact]
    public void PlaceTiles_DrawTheirPictureOnlyInTheNormalView()
    {
        var art = Assert.Single(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(), e => e.Name.LocalName == "PlaceTileArtView");

        Assert.Equal("{Binding Art}", (string?)art.Attribute("Art"));
        Assert.Equal("{DynamicResource DashboardShowDecorations}", (string?)art.Attribute("IsVisible"));
    }

    [Fact]
    public void Notices_StackBeneathTheHeaderWithTheirOwnArrivalTime()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var stack = Named(elements, "NoticeStack");
        var greeting = elements.FindIndex(e => (string?)e.Attribute("Text") == "{Binding Greeting}");

        Assert.Equal("{Binding HeadsUp.Notices}", (string?)stack.Attribute("BindableLayout.ItemsSource"));
        Assert.Contains(stack.Descendants(), e => (string?)e.Attribute("Text") == "{Binding ArrivalText}");
        Assert.Contains(stack.Descendants(), e => e.Name.LocalName == "AnchoredMenuPanel");
        Assert.InRange(elements.IndexOf(stack), 0, greeting - 1);
    }

    private static XElement Named(IEnumerable<XElement> elements, string name) =>
        Assert.Single(elements, e => (string?)e.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2009/xaml") + "Name") == name);

    private static XElement Panel(IEnumerable<XElement>? elements = null) =>
        Assert.Single(
            elements ?? XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(),
            e => e.Name.LocalName == "TodayPanelView");
}
