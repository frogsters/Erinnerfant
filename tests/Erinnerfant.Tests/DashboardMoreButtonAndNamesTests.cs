using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>
/// The shared three-dot button, its dependence on the interaction mode instead of the simple view (issue #76), and the names
/// of the contact grid that depend on the text size (issue #42).
/// </summary>
public sealed class DashboardMoreButtonAndNamesTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    private static string Text(string file) => File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(file));

    // Contact names by text size

    [Theory]
    [InlineData(TextScale.ExtraSmall, true)]
    [InlineData(TextScale.Small, true)]
    [InlineData(TextScale.Normal, true)]
    [InlineData(TextScale.Large, false)]
    [InlineData(TextScale.ExtraLarge, false)]
    public void ContactNames_AreShownUpToTheNormalTextSize(TextScale scale, bool shown)
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(TextScale: scale), SystemAccessibilityState.Default);

        Assert.Equal(shown, appearance.ShowContactNames);
    }

    [Theory]
    [InlineData(TextScale.Normal, true)]
    [InlineData(TextScale.Large, false)]
    public void ContactNames_FollowTheTextSizeLive(TextScale scale, bool shown)
    {
        var settings = new FakeSettingsService();
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());
        appearance.Activate();

        settings.Save(settings.Current with { TextScale = scale });

        Assert.Equal(shown, appearance.ShowContactNames);
    }

    [Fact]
    public void ContactGridTile_HidesTheNameVisuallyButAlwaysKeepsItForScreenReaders()
    {
        var tile = Load("Controls/ContactWidgetTile.xaml").Descendants().ToList();

        var name = Assert.Single(tile, e => (string?)e.Attribute("Text") == "{Binding Name, Converter={StaticResource TileLabelText}}");
        Assert.Equal("{DynamicResource DashboardShowContactNames}", (string?)name.Attribute("IsVisible"));

        var pressed = Assert.Single(tile, e => e.Name.LocalName == "VerticalStackLayout" && e.Elements().Any(b => b.Name.LocalName == "VerticalStackLayout.Behaviors"));
        Assert.Equal("{Binding AccessibleName}", (string?)pressed.Attribute("SemanticProperties.Description"));
        Assert.Contains(name.Ancestors(), a => a == pressed);
    }

    [Fact]
    public void ContactAvatar_AccessibleNameStartsWithTheFullName()
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Anna Huber" };
        var avatar = new ContactAvatarViewModel(contact, string.Empty, () => Task.CompletedTask, [], new WidgetActionMenuViewModel());

        Assert.Contains("Anna Huber", avatar.AccessibleName, StringComparison.Ordinal);
    }

    [Fact]
    public void MainPage_PublishesTheNameAndInteractionModeSwitchesAsResources()
    {
        var code = Text("CodeBehind/Views/MainPage.xaml.cs");
        var keys = Text("CodeBehind/Controls/DashboardResourceKeys.cs");

        Assert.Contains("\"DashboardShowContactNames\"", keys, StringComparison.Ordinal);
        Assert.Contains("\"DashboardInteractionMode\"", keys, StringComparison.Ordinal);
        Assert.Contains("Appearance.ShowContactNames", code, StringComparison.Ordinal);
        Assert.Contains("Appearance.InteractionMode", code, StringComparison.Ordinal);
    }

    // The three-dot button

    [Theory]
    [InlineData("Views/MainPage.xaml", 2)]
    [InlineData("Controls/ContactWidgetTile.xaml", 2)]
    [InlineData("Controls/PlaceWidgetTile.xaml", 1)]
    [InlineData("Controls/ListWidgetTile.xaml", 1)]
    [InlineData("Controls/InteractiveWidgetCard.xaml", 1)]
    public void Contacts_Places_AndTodayShareTheSameThreeDotButton(string file, int expected)
    {
        var elements = Load(file).Descendants().ToList();

        Assert.Equal(expected, elements.Count(e => e.Name.LocalName == "MoreActionsButton"));
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Text") is "{x:Static res:Icons.MoreHoriz}" or "{x:Static res:Icons.MoreVert}");
        Assert.DoesNotContain(elements, e => ((string?)e.Attribute("Style") ?? string.Empty).Contains("MoreButton", StringComparison.Ordinal)
            || ((string?)e.Attribute("Style") ?? string.Empty).Contains("BadgeButton", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSharedThreeDotButton_IsTheRoundDarkButtonOfTheWidgetCardsInA48TouchArea()
    {
        var button = Load("Controls/MoreActionsButton.xaml").Descendants().ToList();

        var area = Assert.Single(button, e => (string?)e.Attribute(X + "Name") == "TouchArea");
        Assert.Equal("{StaticResource WidgetOverlayTouchSize}", (string?)area.Attribute("WidthRequest"));
        Assert.Equal("{StaticResource WidgetOverlayTouchSize}", (string?)area.Attribute("HeightRequest"));
        Assert.Null(area.Attribute("IsVisible"));
        Assert.Contains(button, e => e.Name.LocalName == "Border" && (string?)e.Attribute("Style") == "{StaticResource WidgetOverlayButtonBorder}");
        Assert.Contains(button, e => e.Name.LocalName == "Label" && (string?)e.Attribute("Style") == "{StaticResource WidgetOverlayIconLabel}");
        Assert.DoesNotContain(button, e => e.Name.LocalName == "Button");
    }

    [Fact]
    public void NoOtherThreeDotButtonStyleRemains()
    {
        var styles = Text("Styles/Styles.xaml");

        Assert.DoesNotContain("DashboardMoreButton", styles, StringComparison.Ordinal);
        Assert.DoesNotContain("DashboardContactBadgeButton", styles, StringComparison.Ordinal);
        Assert.Contains("WidgetOverlayButtonBorder", styles, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, InteractionMode.Both, true)]
    [InlineData(true, InteractionMode.Both, true)]
    [InlineData(false, InteractionMode.LongPressOnly, false)]
    [InlineData(true, InteractionMode.ButtonOnly, true)]
    public void ThreeDotButtons_FollowTheInteractionModeNotTheSimpleView(bool simpleView, InteractionMode mode, bool shown)
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(SimpleView: simpleView, InteractionMode: mode), SystemAccessibilityState.Default);

        Assert.Equal(shown, appearance.ShowMoreButtons);
    }

    [Fact]
    public void ThreeDotButtons_FollowTheInteractionModeLive()
    {
        var settings = new FakeSettingsService();
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());
        appearance.Activate();
        Assert.Equal(InteractionMode.Both, appearance.InteractionMode);

        settings.Save(settings.Current with { InteractionMode = InteractionMode.LongPressOnly });
        Assert.Equal(InteractionMode.LongPressOnly, appearance.InteractionMode);

        settings.Save(settings.Current with { SimpleView = true, InteractionMode = InteractionMode.ButtonOnly });
        Assert.Equal(InteractionMode.ButtonOnly, appearance.InteractionMode);
    }
}
