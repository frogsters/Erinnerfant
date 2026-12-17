using Erinnerfant.Models;
using Erinnerfant.Services.News;

namespace Erinnerfant.Tests;

/// <summary>
/// Verifies RSS 2.0, RSS 1.0 (RDF), and Atom 1.0 parsing against representative DACH feed payloads (issues #120, #123).
/// </summary>
public sealed class NewsFeedParserTests
{
    [Fact]
    public void Parse_DerStandardRss20_PreservesTitleSubtitleDateDirectLinkAttributionAndWidestMediaImage()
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
                  <description>&lt;img style="float: right" src="https://i.ds.at/thumb150.jpg"&gt;Unsere Anwendung zeigt, welche zehn Artikel besonders gefragt waren</description>
                  <pubDate>Thu, 17 Dec 2026 19:00:00 Z</pubDate>
                  <group xmlns="http://search.yahoo.com/mrss/">
                    <content width="150" url="https://i.ds.at/thumb150.jpg" />
                    <content width="800" url="https://i.ds.at/full800.jpg" />
                  </group>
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
        Assert.Equal(new Uri("https://i.ds.at/full800.jpg"), article.ImageUrl);
    }

    [Fact]
    public void Parse_OrfRss10Rdf_ParsesTitleLinkAndDcDateWithoutImage()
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
        Assert.Null(article.ImageUrl);
    }

    [Fact]
    public void Parse_TagesschauRss20_ExtractsImageFromContentEncoded()
    {
        const string xml = """
            <?xml version='1.0' encoding='UTF-8'?>
            <rss version="2.0" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:content="http://purl.org/rss/1.0/modules/content/">
              <channel>
                <title>tagesschau.de</title>
                <item>
                  <title>US-Handelsminister streitet Vorwürfe ab</title>
                  <link>https://www.tagesschau.de/ausland/beispiel-102.html</link>
                  <description>Der regierungsinterne Streit spitzt sich weiter zu.</description>
                  <pubDate>Thu, 17 Dec 2026 22:27:17 +0100</pubDate>
                  <content:encoded><![CDATA[<p><a href="https://www.tagesschau.de/ausland/beispiel-102.html"><img src="https://images.tagesschau.de/image/beispiel-112.jpg?width=1920" alt="Foto" /></a></p>]]></content:encoded>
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
        Assert.Equal(new Uri("https://images.tagesschau.de/image/beispiel-112.jpg?width=1920"), article.ImageUrl);
    }

    [Fact]
    public void Parse_DeutschlandfunkRss20Cdata_ExtractsDescriptionImageAndStripsTags()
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
        Assert.Equal(new Uri("https://bilder.deutschlandfunk.de/img.jpg"), article.ImageUrl);
    }

    [Fact]
    public void Parse_SrfNewsRss20_ExtractsWebpImageFromDescription()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0">
              <channel>
                <title>Aktuelle News – SRF</title>
                <item>
                  <title>Abstimmung in der Schweiz</title>
                  <link>https://www.srf.ch/news/schweiz/beispiel</link>
                  <description>&lt;img src="https://www.srf.ch/static/cms/images/320ws/bb6979.webp" hspace="5" align="left" &gt;Die Stimmberechtigten entscheiden am Wochenende.</description>
                  <pubDate>Thu, 17 Dec 2026 21:05:00 +0100</pubDate>
                </item>
              </channel>
            </rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.SrfNewsId)!;
        var items = NewsFeedParser.Parse(xml, source);

        var article = Assert.Single(items);
        Assert.Equal("Abstimmung in der Schweiz", article.Title);
        Assert.Equal("Die Stimmberechtigten entscheiden am Wochenende.", article.Subtitle);
        Assert.Equal("SRF News", article.AttributionText);
        Assert.Equal(new Uri("https://www.srf.ch/static/cms/images/320ws/bb6979.webp"), article.ImageUrl);
    }

    [Fact]
    public void Parse_RssEnclosureAndMediaThumbnail_ExtractsImageAndSkipsAudioEnclosure()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/">
              <channel>
                <item>
                  <title>Mit Image-Enclosure</title>
                  <link>https://example.org/a</link>
                  <enclosure url="https://example.org/audio.mp3" type="audio/mpeg" length="1234" />
                  <enclosure url="https://example.org/photo.jpg" type="image/jpeg" length="5678" />
                </item>
                <item>
                  <title>Mit Extension-Enclosure ohne MIME</title>
                  <link>https://example.org/b</link>
                  <enclosure url="https://example.org/banner.png" />
                </item>
                <item>
                  <title>Mit Media-Thumbnail</title>
                  <link>https://example.org/c</link>
                  <media:thumbnail url="https://example.org/thumb.webp" />
                </item>
                <item>
                  <title>Nur Audio-Enclosure</title>
                  <link>https://example.org/d</link>
                  <enclosure url="https://example.org/podcast.mp3" type="audio/mpeg" />
                </item>
              </channel>
            </rss>
            """;

        var source = new NewsSource("custom-1", "Beispiel", "https://example.org/rss", NewsCountry.Custom, false, true, "Beispiel");
        var items = NewsFeedParser.Parse(xml, source);

        Assert.Equal(4, items.Count);
        Assert.Equal(new Uri("https://example.org/photo.jpg"), items[0].ImageUrl);
        Assert.Equal(new Uri("https://example.org/banner.png"), items[1].ImageUrl);
        Assert.Equal(new Uri("https://example.org/thumb.webp"), items[2].ImageUrl);
        Assert.Null(items[3].ImageUrl);
    }

    [Fact]
    public void Parse_Atom10_UsesAlternateLinkAndExtractsEnclosureImage()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <feed xmlns="http://www.w3.org/2005/Atom">
              <title>Beispielblog</title>
              <entry>
                <title>Atom &amp; RSS in Erinnerfant</title>
                <link rel="self" href="https://example.org/self" />
                <link rel="enclosure" type="image/jpeg" href="https://example.org/cover.jpg" />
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
        Assert.Equal(new Uri("https://example.org/cover.jpg"), article.ImageUrl);
    }

    [Fact]
    public void Parse_RejectsNonHttpImageUrls()
    {
        const string xml = """
            <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/"><channel>
              <item>
                <title>Data URI</title>
                <link>https://example.org/1</link>
                <media:content url="data:image/png;base64,AAAA" medium="image" />
                <description>&lt;img src="javascript:alert(1)"&gt;Text</description>
              </item>
              <item>
                <title>Relative Image</title>
                <link>https://example.org/2</link>
                <enclosure url="/images/local.jpg" type="image/jpeg" />
              </item>
            </channel></rss>
            """;

        var source = NewsSourceCatalog.FindById(NewsSourceCatalog.DerStandardId)!;
        var items = NewsFeedParser.Parse(xml, source);

        Assert.Equal(2, items.Count);
        Assert.All(items, a => Assert.Null(a.ImageUrl));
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
