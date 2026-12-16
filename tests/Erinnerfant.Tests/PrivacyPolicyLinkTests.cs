using System.Xml.Linq;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Links;

namespace Erinnerfant.Tests;

public class PrivacyPolicyLinkTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void PrivacyPolicy_IsThePublicHttpsPageOfTheStoreListing()
    {
        Assert.Equal("https://zdlry.app/erinnerfant/datenschutz/", AppLinks.PrivacyPolicy.AbsoluteUri);
        Assert.Equal(Uri.UriSchemeHttps, AppLinks.PrivacyPolicy.Scheme);
    }

    [Fact]
    public void FlyoutMenu_ShowsThePrivacyPolicyForEveryoneWithResourceTexts()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "FlyoutMenu.xaml")).Descendants().ToList();
        var tap = Assert.Single(elements, e => (string?)e.Attribute("Command") == "{Binding OpenPrivacyPolicyCommand}");
        var entry = tap.Ancestors().First(e => e.Name.LocalName == "Border");

        Assert.Null(entry.Attribute("IsVisible"));
        Assert.Equal("{x:Static strings:AppResources.NavPrivacyPolicyDescription}", (string?)entry.Attribute("SemanticProperties.Description"));
        Assert.Contains(entry.Descendants(), e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.NavPrivacyPolicy}");
    }

    [Fact]
    public void Texts_NameThePolicyAndShowTheAddressWhenNoBrowserOpens()
    {
        Assert.Equal("Datenschutzerklärung", AppResources.NavPrivacyPolicy);
        Assert.Contains("{0}", AppResources.PrivacyPolicyOpenFailed, StringComparison.Ordinal);
    }

    [Fact]
    public void Manifest_LetsTheAppFindABrowserOnAndroid11AndLater()
    {
        var actions = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!
            .Element("queries")!.Elements("intent").ToList();

        Assert.Contains(actions, i => (string?)i.Element("action")?.Attribute(AndroidNs + "name") == "android.intent.action.VIEW"
            && (string?)i.Element("data")?.Attribute(AndroidNs + "scheme") == "https");
        Assert.Contains(actions, i => (string?)i.Element("action")?.Attribute(AndroidNs + "name") == "android.support.customtabs.action.CustomTabsService");
    }
}
