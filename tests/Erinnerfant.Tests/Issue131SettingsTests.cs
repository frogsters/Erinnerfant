using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the calmer settings of issue #131: plain terms instead of jargon, explanations behind the "?" info button,
/// and visual selection cards for further settings.
/// </summary>
public sealed class Issue131SettingsTests
{
    private static readonly string[] BannedTerms = ["Kioskmodus", "Kiosk-Modus", "Kiosk", "Launcher", "RSS", "Feed", "Widget", "Benachrichtigungszugriff", "Check-in", "Score", "Biometrie", "Overlay"];

    /// <summary>Texts that may keep a technical term because they quote an Android system label or an address.</summary>
    private static readonly HashSet<string> Allowlist = new(StringComparer.Ordinal)
    {
        "NewsCustomFeedUrlPlaceholder", // example address https://beispiel.at/rss.xml
    };

    [Fact]
    public void ResxValues_UsePlainTermsInsteadOfJargon()
    {
        var offenders = Texts()
            .Where(t => !Allowlist.Contains(t.Key))
            .SelectMany(t => BannedTerms.Where(term => t.Value.Contains(term, StringComparison.OrdinalIgnoreCase)).Select(term => $"{t.Key} contains '{term}': {t.Value}"))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void RenamedTerms_AreUsedInTheSettings()
    {
        Assert.Equal("App fixieren", AppResources.SettingsTileKiosk);
        Assert.Equal("Eigene Nachrichtenquellen", AppResources.NewsCustomFeedsHeader);
        Assert.Equal("Erinnerfant als Startbildschirm verwenden", AppResources.KioskLauncherTitle);
        Assert.Equal("Erklärung: {0}", AppResources.InfoHintDescriptionFormat);
    }

    [Fact]
    public void SettingsPages_HideDetailedExplanationsBehindInfoButtons()
    {
        foreach (var page in new[] { "AppearanceSettingsPage", "KioskSettingsPage", "ProactiveSettingsPage", "DashboardWidgetSettingsPage", "PhotoSettingsPage", "NewsSettingsPage", "SecuritySettingsPage", "EmergencySettingsPage", "FeatureSettingsPage", "PermissionsSettingsPage", "QuickLaunchSettingsPage", "DemoSettingsPage" })
        {
            var doc = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", page + ".xaml"));
            Assert.Contains(doc.Descendants(), e => e.Name.LocalName == "InfoHintView");
            Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName == "FlexLayout");
        }

        var appearance = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "AppearanceSettingsPage.xaml"));
        Assert.DoesNotContain(appearance.Descendants(), e => e.Name.LocalName == "Label" && (string?)e.Attribute("Text") == "{Binding Hint}");
    }

    [Fact]
    public void InfoHintControl_IsAnAccessibleQuestionMarkButton()
    {
        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "Controls", "InfoHintView.xaml"));
        Assert.Contains("Text=\"?\"", source, StringComparison.Ordinal);
        Assert.Contains("SemanticProperties.Description=\"{Binding AccessibleName}\"", source, StringComparison.Ordinal);
        Assert.Contains("WidthRequest=\"48\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void NewVisualPreviews_DescribeTheirState()
    {
        Assert.True(ChoicePreview.ForHomeScreen(true).ShowsHomeScreen);
        Assert.True(ChoicePreview.ForHomeScreen(false).ShowsOtherApps);
        Assert.True(ChoicePreview.ForPinning(true).ShowsPin);
        Assert.True(ChoicePreview.ForPinning(false).ShowsUnpinned);
        Assert.True(ChoicePreview.ForStartPageLook(false).ShowsPictures);
        Assert.True(ChoicePreview.ForStartPageLook(true).ShowsPlainRows);
        Assert.True(ChoicePreview.ForReadAloud(true).ShowsSpeaker);
        Assert.False(ChoicePreview.ForReadAloud(false).ShowsSpeaker);
        Assert.True(ChoicePreview.ForMascot(true).ShowsMascot);
        Assert.False(ChoicePreview.ForMascot(false).ShowsMascot);
    }

    private static Dictionary<string, string> Texts() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Strings", "AppResources.resx"))
            .Root!
            .Elements("data")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")?.Value ?? string.Empty, StringComparer.Ordinal);
}
