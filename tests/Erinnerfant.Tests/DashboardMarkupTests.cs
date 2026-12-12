using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the calm start page (dashboard) of issues #25 and #29 with its optional diary widget.</summary>
public class DashboardMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void DiaryWidget_IsHiddenWithTheDiaryFeature()
    {
        Assert.Equal("{Binding DiaryWidget.IsAvailable}", (string?)Widget().Attribute("IsVisible"));
    }

    [Fact]
    public void DiaryWidget_UsesTheUnifiedInteractionPattern()
    {
        var widget = Widget();

        Assert.Equal("{Binding DiaryWidget.OpenDiaryCommand}", (string?)widget.Attribute("PrimaryCommand"));
        Assert.Equal("{Binding DiaryWidget.ShowActionsCommand}", (string?)widget.Attribute("SecondaryCommand"));
        Assert.Equal("{Binding DiaryWidget.PreviousDayCommand}", (string?)widget.Attribute("PreviousCommand"));
        Assert.Equal("{Binding DiaryWidget.NextDayCommand}", (string?)widget.Attribute("NextCommand"));
        Assert.Equal("{Binding DiaryWidget.AccessibleText}", (string?)widget.Attribute("Description"));
    }

    [Fact]
    public void DiaryWidget_ShowsTheSummaryInsteadOfARawList()
    {
        var widget = Widget();

        Assert.Contains(widget.Descendants(), e => (string?)e.Attribute("Text") == "{Binding DiaryWidget.SummaryText}");
        Assert.DoesNotContain(widget.Descendants(), e => e.Attribute("BindableLayout.ItemsSource") is not null);
    }

    [Fact]
    public void StartPage_ShowsTheTodayCardDirectlyBeneathTheHelpStripBeforeTheOtherWidgets()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var help = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");
        var widget = elements.IndexOf(Widget(elements));
        var standalone = elements.FindIndex(e => (string?)e.Attribute("IsVisible") == "{Binding TodayCard.IsStandalone}");
        var notices = elements.FindIndex(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "NoticeStack");
        var contacts = elements.FindIndex(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "ContactsSection");

        Assert.True(help >= 0 && help < widget && widget < standalone && standalone < notices && notices < contacts);
    }

    [Fact]
    public void TodayCard_CarriesTheInvitationOnlyForTodayAndOffersItAloneWithoutTheDiary()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
        var prompts = elements.Where(e => e.Name.LocalName == "TodayPromptView").ToList();

        Assert.Equal(2, prompts.Count);
        Assert.Contains(prompts[0].Ancestors(), a => a.Name.LocalName == "InteractiveWidgetCard");
        Assert.Equal("{Binding DiaryWidget.IsToday}", (string?)prompts[0].Parent!.Attribute("IsVisible"));
        Assert.Contains(prompts[1].Ancestors(), a => (string?)a.Attribute("IsVisible") == "{Binding TodayCard.IsStandalone}");
    }

    [Fact]
    public void TodayPromptView_UsesResourcesAndThemeStylesOnly()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/TodayPromptView.xaml")).Descendants().ToList();

        Assert.Equal(2, elements.Count(e => e.Name.LocalName == "Button"));
        Assert.All(elements.Where(e => e.Attribute("Text") is not null), e => Assert.StartsWith("{Binding ", (string?)e.Attribute("Text"), StringComparison.Ordinal));
        Assert.DoesNotContain(elements, e => e.Attributes().Any(a => a.Name.LocalName is "TextColor" or "BackgroundColor" or "FontSize" or "HeightRequest"));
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

    private static XElement Widget(IEnumerable<XElement>? elements = null) =>
        Assert.Single(
            elements ?? XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants(),
            e => e.Name.LocalName == "InteractiveWidgetCard");
}
