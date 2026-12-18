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
