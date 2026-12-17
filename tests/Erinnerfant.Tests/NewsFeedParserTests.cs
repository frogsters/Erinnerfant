using Erinnerfant.Models;
using Erinnerfant.Services.News;

namespace Erinnerfant.Tests;

/// <summary>
/// Verifies RSS 2.0, RSS 1.0 (RDF), and Atom 1.0 parsing against representative DACH feed payloads (issue #120).
/// </summary>
public sealed class NewsFeedParserTests
{
    [Fact]
    public void Parse_DerStandardRss20_PreservesTitleSubtitleDateDirectLinkAndAttribution()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0">
              <channel>
                <title>derStandard.at</title>
                <item>
                  <guid isPermaLink="true">https://www.derstandard.at/story/3000000353244/beispiel?ref=rss</guid>
                  <link>https://www.derstandard.at/story/3000000353244/beispiel?ref=rss</link>
                  <title>DER STANDARD 2026 Wrapped: Diese Themen haben die Community bewegt</title>
                  <description>&lt;img style="float: right" src="https://i.ds.at/img.jpg"&gt;Unsere Anwendung zeigt, welche zehn Artikel besonders gefragt waren</description>
                  <pubDate>Thu, 17 Dec 2026 19:00:00 Z</pubDate>
                </item>
              </channel>
            </rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.DerStandardId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("DER STANDARD 2026 Wrapped: Diese Themen haben die Community bewegt", article.Title);
        Assert.Equal("Unsere Anwendung zeigt, welche zehn Artikel besonders gefragt waren", article.Subtitle);
        Assert.Equal(new Uri("https://www.derstandard.at/story/3000000353244/beispiel?ref=rss"), article.Link);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 19, 0, 0, TimeSpan.Zero), article.PublishedAt);
        Assert.Equal("Artikel von derStandard.at", article.AttributionText);
    }

    [Fact]
    public void Parse_OrfRss10Rdf_ParsesTitleLinkAndDcDate()
    {
        const string xml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <rdf:RDF
              xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"
              xmlns:dc="http://purl.org/dc/elements/1.1/"
              xmlns:orfon="http://rss.orf.at/1.0/"
              xmlns="http://purl.org/rss/1.0/">
              <channel rdf:about="https://orf.at/">
                <title>news.ORF.at</title>
                <link>https://orf.at/</link>
              </channel>
              <item rdf:about="https://orf.at/stories/3451363/">
                <title>Bericht: „Live Aid“-Mitorganisator Harvey Goldsmith ist tot</title>
                <link>https://orf.at/stories/3451363/</link>
                <dc:subject>Kultur</dc:subject>
                <dc:date>2026-12-17T20:19:03+01:00</dc:date>
              </item>
            </rdf:RDF>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.OrfId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("Bericht: „Live Aid“-Mitorganisator Harvey Goldsmith ist tot", article.Title);
        Assert.Equal(string.Empty, article.Subtitle);
        Assert.Equal(new Uri("https://orf.at/stories/3451363/"), article.Link);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 20, 19, 3, TimeSpan.FromHours(1)), article.PublishedAt);
        Assert.Equal("ORF.at", article.AttributionText);
    }

    [Fact]
    public void Parse_TagesschauRss20_ParsesHeadlineTeaserAndTimezoneOffset()
    {
        const string xml = """
            <?xml version='1.0' encoding='UTF-8'?>
            <rss version="2.0" xmlns:dc="http://purl.org/dc/elements/1.1/">
              <channel>
                <title>tagesschau.de</title>
                <item>
                  <title>US-Handelsminister streitet Vorwürfe ab</title>
                  <link>https://www.tagesschau.de/ausland/beispiel-102.html</link>
                  <description>Der regierungsinterne Streit spitzt sich weiter zu.</description>
                  <pubDate>Thu, 17 Dec 2026 22:27:17 +0100</pubDate>
                </item>
              </channel>
            </rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.TagesschauId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("US-Handelsminister streitet Vorwürfe ab", article.Title);
        Assert.Equal("Der regierungsinterne Streit spitzt sich weiter zu.", article.Subtitle);
        Assert.Equal(new Uri("https://www.tagesschau.de/ausland/beispiel-102.html"), article.Link);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 22, 27, 17, TimeSpan.FromHours(1)), article.PublishedAt);
    }

    [Fact]
    public void Parse_DeutschlandfunkRss20Cdata_StripsImageAndBreakTags()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss xmlns:atom="http://www.w3.org/2005/Atom" version="2.0">
              <channel>
                <title>Deutschlandfunk</title>
                <item>
                  <title>Rechtsextremismus - Alternativvorschlag vorgelegt</title>
                  <link>https://www.deutschlandfunk.de/beispiel-100.html</link>
                  <description><![CDATA[<img src="https://bilder.deutschlandfunk.de/img.jpg" alt="Foto"/>Kurz vor der Entscheidung wurde ein Vorschlag vorgelegt.<br clear="all"/><br/>]]></description>
                  <pubDate>Thu, 17 Dec 2026 18:10:00 +0100</pubDate>
                </item>
              </channel>
            </rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.DeutschlandfunkId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("Kurz vor der Entscheidung wurde ein Vorschlag vorgelegt.", article.Subtitle);
        Assert.Equal(new Uri("https://www.deutschlandfunk.de/beispiel-100.html"), article.Link);
    }

    [Fact]
    public void Parse_SrfNewsRss20_ParsesItemCleanly()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0">
              <channel>
                <title>Aktuelle News – SRF</title>
                <item>
                  <title>Abstimmung in der Schweiz</title>
                  <link>https://www.srf.ch/news/schweiz/beispiel</link>
                  <description>Die Stimmberechtigten entscheiden am Wochenende.</description>
                  <pubDate>Thu, 17 Dec 2026 21:05:00 +0100</pubDate>
                </item>
              </channel>
            </rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.SrfNewsId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("Abstimmung in der Schweiz", article.Title);
        Assert.Equal("SRF News", article.AttributionText);
    }

    [Fact]
    public void Parse_Atom10_UsesAlternateLinkSummaryAndPublishedDate()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
              <title>Beispielblog</title>
              <entry>
                <title>Atom &amp; RSS in Erinnerfant</title>
                <link rel="self" href="https://example.org/self" />
                <link rel="alternate" href="https://example.org/artikel/1" />
                <published>2026-12-17T15:30:00Z</published>
                <summary type="html">&lt;p&gt;Ein kurzer &lt;b&gt;Überblick&lt;/b&gt;.&lt;/p&gt;</summary>
              </entry>
            </feed>
            """;

        var source = new NewsSource("custom-1", "Beispielblog", "https://example.org/atom.xml", NewsCountry.Custom, false, true, "Beispielblog");
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("Atom & RSS in Erinnerfant", article.Title);
        Assert.Equal("Ein kurzer Überblick .", article.Subtitle);
        Assert.Equal(new Uri("https://example.org/artikel/1"), article.Link);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 15, 30, 0, TimeSpan.Zero), article.PublishedAt);
    }

    [Fact]
    public void Parse_SkipsNonHttpLinksAndRejectsDtd()
    {
        const string unsafeLinkXml = """
            <rss version="2.0"><channel>
              <item><title>Bad</title><link>javascript:alert(1)</link></item>
              <item><title>Good</title><link>https://example.org/ok</link></item>
            </channel></rss>
            """;
        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.DerStandardId)!;

        var items = NewsFeedParser.Parse(unsafeLinkXml, source);
        Assert.Single(items);
        Assert.Equal("Good", items[0].Title);

        const string xxeXml = """
            <?xml version="1.0"?>
            <!DOCTYPE rss [<!ENTITY xxe SYSTEM "file:///etc/passwd">]>
            <rss version="2.0"><channel><item><title>&xxe;</title><link>https://example.org/a</link></item></channel></rss>
            """;
        Assert.ThrowsAny<Exception>(() => NewsFeedParser.Parse(xxeXml, source));
    }
}
