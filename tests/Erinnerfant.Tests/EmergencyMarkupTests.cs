using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the red help button of issue #21 and its help strip of issue #29 on the start page.</summary>
public class EmergencyMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void StartPage_ShowsTheHelpStripFlushBeneathTheHeaderAndAboveTheContent()
    {
        var elements = Descendants(MainPage).ToList();
        var header = elements.FindIndex(e => (string?)e.Attribute(X + "Name") == "HeaderPanel");
        var help = elements.FindIndex(e => (string?)e.Attribute("Style") == "{StaticResource DashboardHelpStripButton}");
        var scroll = elements.FindIndex(e => e.Name.LocalName == "ScrollView");
        var todayCard = elements.FindIndex(e => e.Name.LocalName == "TodayPanelView");

        Assert.True(header >= 0 && header < help && scroll >= 0 && scroll < todayCard);

        // The strip shares the sticky container with the header, outside the scrolling content and without a gap. The
        // container follows the scroll view, so it is drawn over the content (issue #114).
        var sticky = elements[header].Parent!;
        Assert.True(scroll < elements.IndexOf(sticky));
        Assert.Equal("0", (string?)sticky.Attribute("Spacing"));
        Assert.Contains(sticky, elements[help].Ancestors());
        Assert.DoesNotContain(elements[help].Ancestors(), a => a.Name.LocalName == "ScrollView");
    }

    [Fact]
    public void StartPage_ShowsTheProminentHelpStripOnlyInTheProminentStyle()
    {
        var strip = Assert.Single(HelpButtons(), e => (string?)e.Attribute("Style") == "{StaticResource DashboardHelpStripButton}");

        Assert.Equal("{x:Static strings:AppResources.MainHelpButton}", (string?)strip.Attribute("Text"));
        Assert.Equal("{Binding Appearance.IsHelpProminent}", (string?)strip.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButtonDescription}", (string?)strip.Attribute("SemanticProperties.Description"));
        Assert.Contains(strip.Ancestors(), a => (string?)a.Attribute(X + "Name") == "StickyTop");
    }

    [Fact]
    public void StartPage_ShowsTheCompactSosIconButtonInTheTitleBarOnTheRightAndNotBeneathTheHeader()
    {
        var button = Assert.Single(HelpButtons(), e => (string?)e.Attribute(X + "Name") == "HeaderHelpButton");
        var titleBar = Assert.Single(button.Ancestors(), a => (string?)a.Attribute(X + "Name") == "TitleBar");
        var title = Assert.Single(titleBar.Descendants(), e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.AppTitle}");

        Assert.Contains(button.Ancestors(), a => a.Name.LocalName == "Shell.TitleView");
        Assert.DoesNotContain(button.Ancestors(), a => (string?)a.Attribute(X + "Name") == "StickyTop");
        Assert.Equal("{StaticResource DashboardHeaderHelpButton}", (string?)button.Attribute("Style"));
        Assert.Null(button.Attribute("Text"));
        Assert.Equal("{Binding Appearance.IsHelpCompact}", (string?)button.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButtonDescription}", (string?)button.Attribute("SemanticProperties.Description"));
        Assert.Contains(button.Descendants(), e => e.Name.LocalName == "FontImageSource"
            && (string?)e.Attribute("Glyph") == "{x:Static res:Icons.Emergency}"
            && (string?)e.Attribute("Color") == "{DynamicResource OnEmergency}");

        // The title takes the free width; the icon-only button (issue #71) sits on the right; the pin stays beside the title.
        Assert.Equal("*,Auto", (string?)titleBar.Attribute("ColumnDefinitions"));
        Assert.Null(title.Attribute("Grid.Column"));
        Assert.Equal("1", (string?)button.Ancestors().First(a => a.Parent == titleBar).Attribute("Grid.Column"));
        Assert.Contains(title.Parent!.Elements(), e => (string?)e.Attribute(X + "Name") == "TrackingIcon");
    }

    [Fact]
    public void BothVisibleStyles_StartTheSameHelpFlow()
    {
        var buttons = HelpButtons().ToList();

        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, button => Assert.Equal(RequestHelp, (string?)button.Attribute("Command")));
        Assert.Equal(
            ["{Binding Appearance.IsHelpProminent}", "{Binding Appearance.IsHelpCompact}"],
            buttons.Select(b => (string?)b.Attribute("IsVisible")).Order().Reverse());
    }

    [Fact]
    public void HelpStyleOff_ShowsNeitherButton()
    {
        // Each button is bound to exactly one visible style, so "Hidden" matches neither of them.
        var visibilities = HelpButtons().Select(b => (string?)b.Attribute("IsVisible")).ToList();

        Assert.DoesNotContain("{Binding Appearance.IsHelpShown}", visibilities);
        Assert.All(visibilities, v => Assert.Matches(@"^\{Binding Appearance\.IsHelp(Prominent|Compact)\}$", v!));
    }

    [Fact]
    public void HelpButtonStyles_ShareTheEmergencyColorsAndTheStripIsFullWidthWithoutCorners()
    {
        var prominent = Setters("DashboardHelpStripButton");
        var header = Setters("DashboardHeaderHelpButton");

        Assert.Equal("{StaticResource EmergencyButton}", (string?)XamlStyles.Find("DashboardHelpStripButton").Attribute("BasedOn"));
        Assert.Equal("{StaticResource EmergencyButton}", (string?)XamlStyles.Find("DashboardHeaderHelpButton").Attribute("BasedOn"));
        Assert.Equal("0", prominent["CornerRadius"]);
        Assert.Equal("0", prominent["Margin"]);

        // Neither style repaints the button, so both keep Emergency (red) and OnEmergency (white) of the palette.
        Assert.All(new[] { prominent, header }, setters =>
        {
            Assert.DoesNotContain("BackgroundColor", setters.Keys);
            Assert.DoesNotContain("TextColor", setters.Keys);
            Assert.DoesNotContain("BorderColor", setters.Keys);
        });
    }

    [Fact]
    public void HeaderHelpButton_HasAGenerousTouchTargetAndFitsTheToolbar()
    {
        var header = Setters("DashboardHeaderHelpButton");
        var constant = Assert.Single(
            XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Descendants(),
            e => (string?)e.Attribute(X + "Key") == "HeaderHelpButtonMinHeight");

        Assert.Equal("{StaticResource HeaderHelpButtonMinHeight}", header["MinimumHeightRequest"]);
        Assert.True(double.Parse(constant.Value, System.Globalization.CultureInfo.InvariantCulture) >= 48);
        Assert.False(header.ContainsKey("HeightRequest"));
        Assert.Equal("18", header["FontSize"]);
    }

    [Fact]
    public void StartPage_HidesBothHelpButtonsWithTheirFeature()
    {
        var buttons = HelpButtons().ToList();

        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, button => Assert.Contains(button.Ancestors(), a => (string?)a.Attribute("IsVisible") == "{Binding IsEmergencyHelpAvailable}"));
    }

    [Theory]
    [InlineData("{Binding EmergencyHelp.CancelCommand}", "{x:Static strings:AppResources.EmergencyCancelDescription}")]
    [InlineData("{Binding EmergencyHelp.DismissCommand}", "{x:Static strings:AppResources.EmergencyDismissDescription}")]
    public void UndoAndConfirmationButtons_HaveAnAccessibleName(string command, string description)
    {
        var button = Assert.Single(Descendants(MainPage), e => e.Name.LocalName == "Button" && (string?)e.Attribute("Command") == command);

        Assert.Equal(description, (string?)button.Attribute("SemanticProperties.Description"));
        Assert.Null(button.Attribute("HeightRequest"));
    }

    [Fact]
    public void CancelButton_IsTheLargePrimaryButton()
    {
        var cancel = Assert.Single(Descendants(MainPage), e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.CancelCommand}");

        // Without an explicit style the implicit button style is the primary button.
        Assert.Null(cancel.Attribute("Style"));
        Assert.Contains(cancel.Ancestors(), a => (string?)a.Attribute("IsVisible") == "{Binding EmergencyHelp.IsCountingDown}");
    }

    [Fact]
    public void EmergencyButtonStyle_IsWhiteOnRedWithALargeTouchTarget()
    {
        var setters = XamlStyles.Find("EmergencyButton").Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string?)e.Attribute("Value"));

        Assert.Equal("{DynamicResource Emergency}", setters["BackgroundColor"]);
        Assert.Equal("{DynamicResource OnEmergency}", setters["TextColor"]);
        Assert.Equal("{DynamicResource EmergencyStroke}", setters["BorderColor"]);
        Assert.Equal("{StaticResource EmergencyButtonMinHeight}", setters["MinimumHeightRequest"]);
        Assert.False(setters.ContainsKey("HeightRequest"));
    }

    [Theory]
    [InlineData("IsCountingDown")]
    [InlineData("IsSending")]
    [InlineData("HasConfirmation")]
    public void HelpPanels_UseTheRedOfTheHelpButton(string state)
    {
        // Issue #113: EmergencyStroke is a light salmon in the dark palettes, so the panels and their button text use Emergency.
        var panel = Assert.Single(
            Descendants(MainPage),
            e => e.Name.LocalName == "Border" && (string?)e.Attribute("IsVisible") == "{Binding EmergencyHelp." + state + "}");

        Assert.Equal("{DynamicResource Emergency}", (string?)panel.Attribute("BackgroundColor"));
        Assert.All(panel.Descendants().Where(e => e.Name.LocalName == "Button"), button =>
        {
            Assert.Equal("{DynamicResource Emergency}", (string?)button.Attribute("TextColor"));
            Assert.Equal("{DynamicResource EmergencyText}", (string?)button.Attribute("BackgroundColor"));
        });
    }

    [Fact]
    public void SettingsPage_IsAnEdgeToEdgeAdminPageWithAPhoneKeyboard()
    {
        var elements = Descendants("Views/EmergencySettingsPage.xaml").ToList();

        Assert.Equal("{StaticResource PageScrollView}", (string?)elements.First(e => e.Name.LocalName == "ScrollView").Attribute("Style"));
        Assert.Contains(elements, e => e.Name.LocalName == "Entry" && (string?)e.Attribute("Keyboard") == "Telephone");
        Assert.Contains(elements, e => (string?)e.Attribute("Command") == "{Binding ToggleAutoCallCommand}");
        Assert.All(elements.Where(e => e.Name.LocalName == "Button"), button => Assert.Null(button.Attribute("HeightRequest")));
    }

    [Fact]
    public void SecuritySettings_LinkToTheHelpButtonSettingsWhileTheFeatureIsOn()
    {
        var button = Assert.Single(
            Descendants("Views/SecuritySettingsPage.xaml"),
            e => (string?)e.Attribute("Command") == "{Binding OpenEmergencySettingsCommand}");

        Assert.Contains(button.Ancestors(), a => (string?)a.Attribute("IsVisible") == "{Binding IsEmergencyHelpAvailable}");
    }

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";
    private const string RequestHelp = "{Binding EmergencyHelp.RequestHelpCommand}";

    private static IEnumerable<XElement> HelpButtons() =>
        Descendants(MainPage).Where(e => e.Name.LocalName == "Button" && (string?)e.Attribute("Command") == RequestHelp);

    private static Dictionary<string, string?> Setters(string style) =>
        XamlStyles.Find(style).Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string?)e.Attribute("Value"));

    private static IEnumerable<XElement> Descendants(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants();
}
