using Erinnerfant.Models;
using Erinnerfant.Services.News;

namespace Erinnerfant.Tests;

/// <summary>
/// Verifies domain restriction rules, homepage URL resolution, and WebView text zoom mapping (issue #123).
/// </summary>
public sealed class NewsDomainPolicyTests
{
    [Theory]
    [InlineData("https://www.derstandard.at/story/123", "derstandard.at")]
    [InlineData("https://orf.at/stories/3451314/", "orf.at")]
    [InlineData("https://www.tagesschau.de/ausland/test.html", "tagesschau.de")]
    [InlineData("https://www.deutschlandfunk.de/nachrichten-100.html", "deutschlandfunk.de")]
    [InlineData("https://www.srf.ch/news", "srf.ch")]
    [InlineData("https://lokal.example.at/feed.xml", "lokal.example.at")]
    public void GetAllowedDomain_StripsLeadingWwwAndNormalizesHost(string url, string expectedDomain)
    {
        Assert.Equal(expectedDomain, NewsDomainPolicy.GetAllowedDomain(new Uri(url)));
    }

    [Theory]
    [InlineData("https://derstandard.at/inland", "derstandard.at", true)]
    [InlineData("https://www.derstandard.at/story/123", "derstandard.at", true)]
    [InlineData("https://mobil.derstandard.at/story/123", "derstandard.at", true)]
    [InlineData("https://sport.orf.at/stories/1/", "orf.at", true)]
    [InlineData("https://notderstandard.at/story/123", "derstandard.at", false)]
    [InlineData("https://derstandard.at.evil.example/story/123", "derstandard.at", false)]
    [InlineData("https://example.org/other", "derstandard.at", false)]
    [InlineData("javascript:alert(1)", "derstandard.at", false)]
    [InlineData("mailto:redaktion@derstandard.at", "derstandard.at", false)]
    public void IsAllowedNavigation_AllowsSameDomainAndSubdomainsOnly(string targetUrl, string allowedDomain, bool expected)
    {
        Assert.Equal(expected, NewsDomainPolicy.IsAllowedNavigation(new Uri(targetUrl), allowedDomain));
    }

    [Fact]
    public void EvaluateNavigation_OpensExternalLinksWhenAllowed_AndBlocksInKioskMode()
    {
        var sameDomain = new Uri("https://wien.orf.at/stories/1/");
        var otherDomain = new Uri("https://example.org/external");
        var unsafeScheme = new Uri("tel:+43123456");

        Assert.Equal(NewsWebNavigationDecision.AllowInWebView, NewsDomainPolicy.EvaluateNavigation(sameDomain, "orf.at", areExternalAppsAllowed: true));
        Assert.Equal(NewsWebNavigationDecision.AllowInWebView, NewsDomainPolicy.EvaluateNavigation(sameDomain, "orf.at", areExternalAppsAllowed: false));

        Assert.Equal(NewsWebNavigationDecision.OpenExternally, NewsDomainPolicy.EvaluateNavigation(otherDomain, "orf.at", areExternalAppsAllowed: true));
        Assert.Equal(NewsWebNavigationDecision.Block, NewsDomainPolicy.EvaluateNavigation(otherDomain, "orf.at", areExternalAppsAllowed: false));

        Assert.Equal(NewsWebNavigationDecision.Block, NewsDomainPolicy.EvaluateNavigation(unsafeScheme, "orf.at", areExternalAppsAllowed: true));
        Assert.Equal(NewsWebNavigationDecision.Block, NewsDomainPolicy.EvaluateNavigation(null, "orf.at", areExternalAppsAllowed: true));
    }

    [Fact]
    public void TryResolveHomepageUri_ReturnsConfiguredHomepagesForDachSourcesAndHostRootForCustomFeeds()
    {
        foreach (var source in NewsSourceCatalog.Preconfigured)
        {
            Assert.True(NewsSourceCatalog.TryResolveHomepageUri(source, out var uri));
            Assert.NotNull(uri);
            Assert.Equal(source.HomepageUrl, uri!.AbsoluteUri);
        }

        var custom = new NewsSource("custom-1", "Lokal", "https://news.example.at/rss/all.xml", NewsCountry.Custom, false, true, "Lokal");
        Assert.True(NewsSourceCatalog.TryResolveHomepageUri(custom, out var customHome));
        Assert.Equal(new Uri("https://news.example.at/"), customHome);
    }

    [Fact]
    public void NewsArticleTextZoom_MapsTextScaleAndClampsSteps()
    {
        Assert.Equal(85, NewsArticleTextZoom.FromTextScale(TextScale.ExtraSmall));
        Assert.Equal(90, NewsArticleTextZoom.FromTextScale(TextScale.Small));
        Assert.Equal(100, NewsArticleTextZoom.FromTextScale(TextScale.Normal));
        Assert.Equal(120, NewsArticleTextZoom.FromTextScale(TextScale.Large));
        Assert.Equal(140, NewsArticleTextZoom.FromTextScale(TextScale.ExtraLarge));

        Assert.Equal(115, NewsArticleTextZoom.StepUp(100));
        Assert.Equal(NewsArticleTextZoom.MaxZoomPercent, NewsArticleTextZoom.StepUp(NewsArticleTextZoom.MaxZoomPercent));
        Assert.Equal(85, NewsArticleTextZoom.StepDown(100));
        Assert.Equal(NewsArticleTextZoom.MinZoomPercent, NewsArticleTextZoom.StepDown(NewsArticleTextZoom.MinZoomPercent));
    }
}
