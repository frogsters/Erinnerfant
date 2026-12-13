using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the swipe into the app drawer, its visible way back and the shared section headers (issue #78).</summary>
public class Issue78AppDrawerTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void StartPage_OpensTheDrawerWithASwipeToTheLeftOnTheScrollingContentOnly()
    {
        var swipe = Assert.Single(Page().Descendants(), e => e.Name.LocalName == "SwipeGestureRecognizer" && (string?)e.Attribute("Direction") == "Left");
        var layout = swipe.Parent!.Parent!;

        Assert.Equal("{Binding OpenAppDrawerBySwipeCommand}", (string?)swipe.Attribute("Command"));
        Assert.Equal("VerticalStackLayout", layout.Name.LocalName);
        Assert.Equal("ScrollView", layout.Parent!.Name.LocalName);
        Assert.Equal("Transparent", (string?)layout.Attribute("BackgroundColor"));
        Assert.DoesNotContain(Page().Descendants(), e => e.Name.LocalName == "PanGestureRecognizer");
    }

    [Fact]
    public void Swipe_IsIgnoredWhileAnOverlayOrTheDrawerIsOpen()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Navigation", "MainViewModel.cs"));

        Assert.Contains("_menus.IsOpen || Lists.IsOverlayOpen || Apps.IsDrawerOpen", code, StringComparison.Ordinal);
        Assert.Contains("Apps.OpenDrawerCommand.Execute(null)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Overlays_SitAboveTheSwipeableContentInTheSamePageGrid()
    {
        var page = Page();
        var swipeable = Assert.Single(page.Descendants(), e => e.Name.LocalName == "SwipeGestureRecognizer" && (string?)e.Attribute("Direction") == "Left").Parent!.Parent!;
        var scroll = swipeable.Parent!;
        var grid = scroll.Parent!;
        var siblings = grid.Elements().ToList();

        foreach (var overlay in new[] { "ListOverlay", "AppDrawer", "ActionMenuOverlay" })
        {
            var element = Assert.Single(siblings, e => (string?)e.Attribute(X + "Name") == overlay);
            Assert.True(siblings.IndexOf(element) > siblings.IndexOf(scroll), overlay + " must be drawn above the content.");
            Assert.Equal("2", (string?)element.Attribute("Grid.RowSpan"));
        }
    }

    [Fact]
    public void AllAppsButton_StaysAsAVisibleFallbackOfAtLeast56Dp()
    {
        var button = Assert.Single(Page().Descendants(), e => (string?)e.Attribute(X + "Name") == "AppsDrawerButton");

        Assert.Equal("{Binding Apps.OpenDrawerCommand}", (string?)button.Attribute("Command"));
        Assert.Equal("{Binding Apps.ShowDrawerButton}", (string?)button.Attribute("IsVisible"));
        Assert.Equal("{StaticResource DashboardTextButton}", (string?)button.Attribute("Style"));
        Assert.Equal("{StaticResource ButtonMinHeight}", XamlStyles.Find("PrimaryButton").Elements().SingleOrDefault(e => (string?)e.Attribute("Property") == "MinimumHeightRequest")?.Attribute("Value")?.Value);
    }

    [Fact]
    public void Drawer_HasALargeBackButtonWithIconAndTextAndClosesWithASwipeToTheRight()
    {
        var drawer = Assert.Single(Page().Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawer");
        var back = Assert.Single(drawer.Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawerBackButton");
        var swipe = Assert.Single(drawer.Elements().First().Elements(), e => e.Name.LocalName == "SwipeGestureRecognizer");

        Assert.Equal("{Binding Apps.CloseDrawerCommand}", (string?)back.Attribute("Command"));
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsDrawerBack}", (string?)back.Attribute("Text"));
        Assert.Equal("{StaticResource ButtonMinHeight}", (string?)back.Attribute("MinimumHeightRequest"));
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsDrawerBackDescription}", (string?)back.Attribute("SemanticProperties.Description"));
        Assert.Contains(back.Descendants(), e => (string?)e.Attribute("Glyph") == "{x:Static res:Icons.ChevronLeft}");
        Assert.Equal("Right", (string?)swipe.Attribute("Direction"));
        Assert.Equal("{Binding Apps.CloseDrawerCommand}", (string?)swipe.Attribute("Command"));
    }

    [Fact]
    public void SystemBack_ClosesTheDrawerBeforeAnythingElse()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Views/MainPage.xaml.cs"));

        Assert.Contains("_viewModel.Apps.CloseDrawerCommand.Execute(null)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Drawer_UsesTheSharedSectionHeaderForEverySectionAndNoOldHeaderStyles()
    {
        var drawer = Assert.Single(Page().Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawer");
        var headers = drawer.Descendants().Where(e => e.Name.LocalName == "SectionHeaderView").Select(e => (string?)e.Attribute("Title")).ToList();

        Assert.Equal(["{x:Static strings:AppResources.DashboardAppsRecentTitle}", "{x:Static strings:AppResources.DashboardAppsAllApps}"], headers);
        Assert.DoesNotContain(drawer.Descendants(), e => (string?)e.Attribute("Style") is "{StaticResource DashboardSectionTitleLabel}" or "{StaticResource DashboardSectionDivider}");
    }

    [Fact]
    public void DrawerTexts_AreResources()
    {
        var drawer = Assert.Single(Page().Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawer");

        Assert.Equal("Zurück", Erinnerfant.Resources.Strings.AppResources.DashboardAppsDrawerBack);
        Assert.Equal("Zurück zur Startseite", Erinnerfant.Resources.Strings.AppResources.DashboardAppsDrawerBackDescription);
        Assert.All(drawer.DescendantsAndSelf().Select(e => (string?)e.Attribute("Text")).Where(t => t is not null), t => Assert.True(t!.StartsWith('{'), "Hard-coded text: " + t));
    }

    private static XElement Page() => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Root!;
}
