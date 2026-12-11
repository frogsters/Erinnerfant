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
        var help = elements.FindIndex(e => (string?)e.Attribute("Command") == RequestHelp);
        var scroll = elements.FindIndex(e => e.Name.LocalName == "ScrollView");
        var logAction = elements.FindIndex(e => e.Name.LocalName == "ActionCard" && (string?)e.Attribute("Command") == "{Binding GoToLogEventCommand}");

        Assert.True(header >= 0 && header < help && help < scroll && scroll < logAction);

        // The strip shares the sticky container with the header, outside the scrolling content and without a gap.
        var sticky = elements[header].Parent!;
        Assert.Equal("0", (string?)sticky.Attribute("Spacing"));
        Assert.Contains(sticky, elements[help].Ancestors());
        Assert.DoesNotContain(elements[help].Ancestors(), a => a.Name.LocalName == "ScrollView");
    }

    [Theory]
    [InlineData("DashboardHelpStripButton", "MainHelpButton", "{Binding Appearance.IsHelpProminent}")]
    [InlineData("DashboardHelpCompactButton", "MainHelpCompactButton", "{Binding Appearance.IsHelpCompact}")]
    public void StartPage_OffersTheProminentAndTheCompactHelpStrip(string style, string text, string visibility)
    {
        var button = Assert.Single(HelpButtons(), e => (string?)e.Attribute("Style") == $"{{StaticResource {style}}}");

        Assert.Equal($"{{x:Static strings:AppResources.{text}}}", (string?)button.Attribute("Text"));
        Assert.Equal(visibility, (string?)button.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButtonDescription}", (string?)button.Attribute("SemanticProperties.Description"));
    }

    [Fact]
    public void HelpStripStyles_AreFullWidthWithoutCornersAndTheCompactOneWithoutFrame()
    {
        var prominent = Setters("DashboardHelpStripButton");
        var compact = Setters("DashboardHelpCompactButton");

        Assert.Equal("{StaticResource EmergencyButton}", (string?)XamlStyles.Find("DashboardHelpStripButton").Attribute("BasedOn"));
        Assert.Equal("0", prominent["CornerRadius"]);
        Assert.Equal("0", prominent["Margin"]);
        Assert.Equal("0", compact["CornerRadius"]);
        Assert.Equal("0", compact["BorderWidth"]);
        Assert.Equal("Transparent", compact["BackgroundColor"]);
        Assert.Equal("{DynamicResource DashboardHelpCompactText}", compact["TextColor"]);
    }

    [Fact]
    public void StartPage_HidesTheHelpButtonWithItsFeature()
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
