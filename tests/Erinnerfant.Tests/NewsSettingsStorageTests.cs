using System.Net;
using System.Text;
using Erinnerfant.Models;
using Erinnerfant.Services.News;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the DACH catalog defaults (all off), storage serialization, URL validation, and RSS aggregation (issue #120).
/// </summary>
public sealed class NewsSettingsStorageTests
{
    [Fact]
    public void PreconfiguredCatalog_HasAllFiveDachSourcesOffByDefault_WithDerStandardFirst_AndNoApaOts()
    {
        var catalog = NewsSourceCatalog.Preconfigured;

        Assert.Equal(5, catalog.Count);
        Assert.All(catalog, s =>
        {
            Assert.True(s.IsPreconfigured);
            Assert.False(s.IsEnabled);
            Assert.True(NewsFeedUrlValidator.TryNormalizeHttpUri(s.FeedUrl, out _));
        });

        Assert.Equal(NewsSourceCatalog.DerStandardId, catalog[0].Id);
        Assert.Equal("Artikel von derStandard.at", catalog[0].AttributionText);
        Assert.Equal(NewsCountry.Austria, catalog[0].Country);
        Assert.Equal(NewsSourceCatalog.OrfId, catalog[1].Id);
        Assert.Equal(NewsSourceCatalog.TagesschauId, catalog[2].Id);
        Assert.Equal(NewsSourceCatalog.DeutschlandfunkId, catalog[3].Id);
        Assert.Equal(NewsSourceCatalog.SrfNewsId, catalog[4].Id);
        Assert.DoesNotContain(catalog, s => s.Name.Contains("APA", StringComparison.OrdinalIgnoreCase) || s.FeedUrl.Contains("ots.at", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EnabledPreconfiguredStorage_EmptyMeansAllOff_AndRoundTripsCanonicalOrder()
    {
        Assert.Empty(NewsSettingsStorage.ReadEnabledPreconfigured(null));
        Assert.Empty(NewsSettingsStorage.ReadEnabledPreconfigured(""));

        var serialized = NewsSettingsStorage.WriteEnabledPreconfigured([NewsSourceCatalog.SrfNewsId, NewsSourceCatalog.DerStandardId, "unknown-id"]);
        Assert.Equal("at-derstandard,ch-srf", serialized);

        var readBack = NewsSettingsStorage.ReadEnabledPreconfigured(serialized, NullLogger.Instance);
        Assert.Equal(2, readBack.Count);
        Assert.Contains(NewsSourceCatalog.DerStandardId, readBack);
        Assert.Contains(NewsSourceCatalog.SrfNewsId, readBack);
    }

    [Fact]
    public void CustomFeedsStorage_RoundTripsAndIgnoresCorruptJson()
    {
        var feeds = new List<NewsSource>
        {
            new("custom-1", "Lokalzeitung", "https://lokal.example.at/rss.xml", NewsCountry.Custom, false, true, "Lokalzeitung"),
            new("custom-2", "Kulturblog", "http://kultur.example.de/feed", NewsCountry.Custom, false, false, "Kulturblog"),
        };

        var json = NewsSettingsStorage.WriteCustomFeeds(feeds);
        var loaded = NewsSettingsStorage.ReadCustomFeeds(json, NullLogger.Instance);

        Assert.Equal(2, loaded.Count);
        Assert.Equal("Lokalzeitung", loaded[0].Name);
        Assert.True(loaded[0].IsEnabled);
        Assert.Equal("Kulturblog", loaded[1].Name);
        Assert.False(loaded[1].IsEnabled);

        Assert.Empty(NewsSettingsStorage.ReadCustomFeeds("{not-valid-json", NullLogger.Instance));
    }

    [Theory]
    [InlineData("https://www.derstandard.at/rss", true)]
    [InlineData("http://example.org/feed.xml", true)]
    [InlineData("  https://example.org/atom  ", true)]
    [InlineData("", false)]
    [InlineData("ftp://example.org/feed.xml", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("not a url", false)]
    public void UrlValidator_AcceptsOnlyHttpAndHttps(string input, bool expected)
    {
        Assert.Equal(expected, NewsFeedUrlValidator.TryNormalizeHttpUri(input, out _));
    }

    [Fact]
    public async Task RssNewsService_MergesSortsNewestFirstAndToleratesSingleFeedFailure()
    {
        var standard = NewsSourceCatalog.FindById(NewsSourceCatalog.DerStandardId)! with { IsEnabled = true };
        var orf = NewsSourceCatalog.FindById(NewsSourceCatalog.OrfId)! with { IsEnabled = true };
        var broken = new NewsSource("custom-broken", "Defekt", "https://broken.example/rss", NewsCountry.Custom, false, true, "Defekt");

        var settings = new FakeNewsSettingsService([standard, orf, broken]);
        var handler = new StubHttpMessageHandler(url =>
        {
            if (url == standard.FeedUrl)
            {
                return (HttpStatusCode.OK, """
                    <rss version="2.0"><channel>
                      <item><title>Älterer Standard-Artikel</title><link>https://www.derstandard.at/story/1</link><pubDate>Thu, 17 Dec 2026 18:00:00 Z</pubDate></item>
                    </channel></rss>
                    """);
            }

            if (url == orf.FeedUrl)
            {
                return (HttpStatusCode.OK, """
                    <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns="http://purl.org/rss/1.0/">
                      <item rdf:about="https://orf.at/stories/2/"><title>Neuerer ORF-Artikel</title><link>https://orf.at/stories/2/</link><dc:date>2026-12-17T21:00:00+01:00</dc:date></item>
                    </rdf:RDF>
                    """);
            }

            return (HttpStatusCode.ServiceUnavailable, "");
        });

        using var client = new HttpClient(handler);
        var service = new RssNewsService(client, settings, NullLogger<RssNewsService>.Instance);

        var result = await service.LoadArticlesAsync();

        Assert.Equal(2, result.Articles.Count);
        Assert.Equal("Neuerer ORF-Artikel", result.Articles[0].Title);
        Assert.Equal("Älterer Standard-Artikel", result.Articles[1].Title);
        Assert.Equal(["Defekt"], result.FailedSourceNames);
    }

    private sealed class FakeNewsSettingsService(IReadOnlyList<NewsSource> sources) : INewsSettingsService
    {
        public event EventHandler? Changed { add { } remove { } }
        public IReadOnlyList<NewsSource> GetAllSources() => sources;
        public IReadOnlyList<NewsSource> GetEnabledSources() => sources.Where(s => s.IsEnabled).ToList();
        public void SetSourceEnabled(string sourceId, bool isEnabled) { }
        public NewsSource AddCustomFeed(string name, string feedUrl) => throw new NotSupportedException();
        public bool RemoveCustomFeed(string sourceId) => false;
    }

    private sealed class StubHttpMessageHandler(Func<string, (HttpStatusCode Status, string Body)> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (status, body) = responder(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/xml")
            });
        }
    }
}
