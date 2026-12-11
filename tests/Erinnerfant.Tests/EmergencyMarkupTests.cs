using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the red help button of issue #21 on the start page.</summary>
public class EmergencyMarkupTests
{
    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void StartPage_ShowsTheRedHelpButtonBelowTheLogActionAndAboveTheTimeline()
    {
        var elements = Descendants(MainPage).ToList();
        var logAction = elements.FindIndex(e => e.Name.LocalName == "ActionCard" && (string?)e.Attribute("Command") == "{Binding GoToLogEventCommand}");
        var helpButton = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");
        var timeline = elements.FindIndex(e => e.Name.LocalName == "SwipeGestureRecognizer");

        Assert.InRange(helpButton, logAction + 1, timeline);
        Assert.Equal("{StaticResource EmergencyButton}", (string?)elements[helpButton].Attribute("Style"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButton}", (string?)elements[helpButton].Attribute("Text"));
        Assert.Equal("{x:Static strings:AppResources.MainHelpButtonDescription}", (string?)elements[helpButton].Attribute("SemanticProperties.Description"));
    }

    [Fact]
    public void StartPage_HidesTheHelpButtonWithItsFeature()
    {
        var helpButton = Assert.Single(Descendants(MainPage), e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");

        Assert.Contains(helpButton.Ancestors(), a => (string?)a.Attribute("IsVisible") == "{Binding IsEmergencyHelpAvailable}");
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

    private static IEnumerable<XElement> Descendants(string file) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants();
}
