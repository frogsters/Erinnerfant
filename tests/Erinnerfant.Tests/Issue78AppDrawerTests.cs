using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the swipe into the app drawer, its visible way back and the shared section headers (issue #78).</summary>
public class Issue78AppDrawerTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void StartPage_RecognizesTheSwipeForTheWholeWindowNotWithAGestureRecognizerInsideTheScrollView()
    {
        // A SwipeGestureRecognizer inside a ScrollView is not reliably triggered on Android; the window observes the touches.
        Assert.DoesNotContain(Page().Descendants(), e => e.Name.LocalName is "SwipeGestureRecognizer" or "PanGestureRecognizer");

        var activity = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MainActivity.cs"));
        Assert.Contains("override bool DispatchTouchEvent", activity, StringComparison.Ordinal);
        Assert.Contains("AndroidTouchSwipeObserver.Observe(", activity, StringComparison.Ordinal);
        Assert.Contains("base.DispatchTouchEvent(e)", activity, StringComparison.Ordinal);
    }

    [Fact]
    public void Swipe_IsIgnoredWhileAnOverlayIsOpen_AndOnlyHeardWhileTheStartPageIsShown()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Navigation", "MainViewModel.cs"));

        Assert.Contains("_menus.IsOpen || Lists.IsOverlayOpen", code, StringComparison.Ordinal);
        Assert.Contains("Apps.HandleSwipe(direction)", code, StringComparison.Ordinal);
        Assert.Contains("_swipes.Swiped += OnSwiped", code, StringComparison.Ordinal);
        Assert.Contains("_swipes.Swiped -= OnSwiped", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Overlays_SitAboveTheScrollingContentInTheSamePageGrid()
    {
        var page = Page();
        var scroll = Assert.Single(page.Descendants(), e => (string?)e.Attribute(X + "Name") == "ContentScroll");
        var siblings = scroll.Parent!.Elements().ToList();

        foreach (var overlay in new[] { "ListOverlay", "AppDrawer", "ActionMenuOverlay" })
        {
            var element = Assert.Single(siblings, e => (string?)e.Attribute(X + "Name") == overlay);
            Assert.True(siblings.IndexOf(element) > siblings.IndexOf(scroll), overlay + " must be drawn above the content.");
            Assert.Null(element.Attribute("Grid.RowSpan"));
        }

        // One grid cell for all children, so every overlay covers the whole page.
        Assert.Null(scroll.Parent!.Attribute("RowDefinitions"));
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
    public void Drawer_HasALargeBackButtonWithIconAndText()
    {
        var drawer = Assert.Single(Page().Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawer");
        var back = Assert.Single(drawer.Descendants(), e => (string?)e.Attribute(X + "Name") == "AppDrawerBackButton");

        Assert.Equal("{Binding Apps.CloseDrawerCommand}", (string?)back.Attribute("Command"));
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsDrawerBack}", (string?)back.Attribute("Text"));
        Assert.Equal("{StaticResource ButtonMinHeight}", (string?)back.Attribute("MinimumHeightRequest"));
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsDrawerBackDescription}", (string?)back.Attribute("SemanticProperties.Description"));
        Assert.Contains(back.Descendants(), e => (string?)e.Attribute("Glyph") == "{x:Static res:Icons.ChevronLeft}");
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
