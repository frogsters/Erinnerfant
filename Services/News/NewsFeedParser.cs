using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Parses RSS 2.0, RSS 1.0 (RDF, e.g. ORF.at), and Atom 1.0 feeds into <see cref="NewsArticle"/> items while
/// preserving headline, subtitle text, publication date, direct original article URL (issue #120),
/// and optional preview image URL (issue #123).
/// </summary>
public static partial class NewsFeedParser
{
    private static readonly XNamespace RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Rss10Namespace = "http://purl.org/rss/1.0/";
    private static readonly XNamespace DublinCoreNamespace = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace AtomNamespace = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace ContentEncodedNamespace = "http://purl.org/rss/1.0/modules/content/";
    private static readonly XNamespace MediaRssNamespace = "http://search.yahoo.com/mrss/";
    private static readonly XNamespace MediaRssNamespaceNoSlash = "http://search.yahoo.com/mrss";

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif", ".avif"];

    /// <summary>
    /// Parses the XML <paramref name="xmlContent"/> of a feed belonging to <paramref name="source"/>.
    /// </summary>
    /// <param name="xmlContent">Raw XML payload downloaded from the feed.</param>
    /// <param name="source">The source metadata used for attribution.</param>
    /// <param name="maxItems">Maximum number of items to return (0 or negative returns all).</param>
    /// <returns>The parsed articles in feed order, skipping entries without a valid title or HTTP(S) link.</returns>
    public static IReadOnlyList<NewsArticle> Parse(string xmlContent, NewsSource source, int maxItems = 25)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return [];
        }

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };

        using var stringReader = new StringReader(xmlContent);
        using var xmlReader = XmlReader.Create(stringReader, settings);
        var document = XDocument.Load(xmlReader, LoadOptions.None);
        var root = document.Root;
        if (root is null)
        {
            return [];
        }

        var articles = root.Name == AtomNamespace + "feed" || string.Equals(root.Name.LocalName, "feed", StringComparison.OrdinalIgnoreCase)
            ? ParseAtom(root, source)
            : root.Name == RdfNamespace + "RDF" || string.Equals(root.Name.LocalName, "RDF", StringComparison.OrdinalIgnoreCase)
                ? ParseRdf(root, source)
                : ParseRss20(root, source);

        return maxItems > 0 && articles.Count > maxItems
            ? articles.Take(maxItems).ToList()
            : articles;
    }

    private static List<NewsArticle> ParseRss20(XElement root, NewsSource source)
    {
        var channel = root.Element("channel") ?? root;
        var items = channel.Elements("item");
        var result = new List<NewsArticle>();
        foreach (var item in items)
        {
            var title = NormalizePlainText(item.Element("title")?.Value);
            var linkRaw = item.Element("link")?.Value;
            if (string.IsNullOrEmpty(title) || !NewsFeedUrlValidator.TryNormalizeHttpUri(linkRaw, out var link) || link is null)
            {
                continue;
            }

            var descriptionRaw = item.Element("description")?.Value;
            var contentEncodedRaw = item.Element(ContentEncodedNamespace + "encoded")?.Value;
            var subtitle = StripHtmlToPlainText(descriptionRaw);
            var dateRaw = item.Element("pubDate")?.Value ?? item.Element(DublinCoreNamespace + "date")?.Value;
            var publishedAt = TryParseDate(dateRaw);
            var imageUrl = ExtractImageUrl(item, contentEncodedRaw, descriptionRaw);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText,
                imageUrl));
        }

        return result;
    }

    private static List<NewsArticle> ParseRdf(XElement root, NewsSource source)
    {
        var items = root.Elements(Rss10Namespace + "item");
        if (!items.Any())
        {
            items = root.Elements().Where(e => string.Equals(e.Name.LocalName, "item", StringComparison.OrdinalIgnoreCase));
        }

        var result = new List<NewsArticle>();
        foreach (var item in items)
        {
            var title = NormalizePlainText(
                item.Element(Rss10Namespace + "title")?.Value
                ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value);
            var linkRaw =
                item.Element(Rss10Namespace + "link")?.Value
                ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "link")?.Value
                ?? item.Attribute(RdfNamespace + "about")?.Value;

            if (string.IsNullOrEmpty(title) || !NewsFeedUrlValidator.TryNormalizeHttpUri(linkRaw, out var link) || link is null)
            {
                continue;
            }

            var descriptionRaw =
                item.Element(Rss10Namespace + "description")?.Value
                ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value;
            var contentEncodedRaw = item.Element(ContentEncodedNamespace + "encoded")?.Value;
            var subtitle = StripHtmlToPlainText(descriptionRaw);
            var dateRaw = item.Element(DublinCoreNamespace + "date")?.Value;
            var publishedAt = TryParseDate(dateRaw);
            var imageUrl = ExtractImageUrl(item, contentEncodedRaw, descriptionRaw);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText,
                imageUrl));
        }

        return result;
    }

    private static List<NewsArticle> ParseAtom(XElement root, NewsSource source)
    {
        var ns = root.Name.Namespace;
        var entries = root.Elements(ns + "entry");
        var result = new List<NewsArticle>();
        foreach (var entry in entries)
        {
            var title = NormalizePlainText(entry.Element(ns + "title")?.Value);
            var linkElement =
                entry.Elements(ns + "link").FirstOrDefault(e =>
                    string.Equals((string?)e.Attribute("rel"), "alternate", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace((string?)e.Attribute("href")))
                ?? entry.Elements(ns + "link").FirstOrDefault(e =>
                    !string.Equals((string?)e.Attribute("rel"), "enclosure", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace((string?)e.Attribute("href")));

            var linkRaw = (string?)linkElement?.Attribute("href");
            if (string.IsNullOrEmpty(title) || !NewsFeedUrlValidator.TryNormalizeHttpUri(linkRaw, out var link) || link is null)
            {
                continue;
            }

            var summaryRaw = entry.Element(ns + "summary")?.Value;
            var contentRaw = entry.Element(ns + "content")?.Value;
            var subtitle = StripHtmlToPlainText(summaryRaw ?? contentRaw);
            var dateRaw = entry.Element(ns + "published")?.Value ?? entry.Element(ns + "updated")?.Value;
            var publishedAt = TryParseDate(dateRaw);
            var imageUrl = ExtractImageUrl(entry, contentRaw, summaryRaw, ns);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText,
                imageUrl));
        }

        return result;
    }

    /// <summary>
    /// Extracts the best safe HTTP(S) preview image URL from a feed item (issue #123):
    /// Media RSS (<c>media:content</c> / <c>media:group</c>, picking the widest image), <c>media:thumbnail</c>,
    /// RSS/Atom image enclosures, and <c>&lt;img src="..."&gt;</c> inside HTML descriptions or <c>content:encoded</c>.
    /// </summary>
    private static Uri? ExtractImageUrl(
        XElement item,
        string? primaryHtml,
        string? secondaryHtml,
        XNamespace? atomNamespace = null)
    {
        var mediaContent = ExtractBestMediaContentUrl(item);
        if (mediaContent is not null)
        {
            return mediaContent;
        }

        var mediaThumbnail = ExtractMediaThumbnailUrl(item);
        if (mediaThumbnail is not null)
        {
            return mediaThumbnail;
        }

        var enclosure = ExtractEnclosureImageUrl(item, atomNamespace);
        if (enclosure is not null)
        {
            return enclosure;
        }

        return ExtractHtmlImageUrl(primaryHtml) ?? ExtractHtmlImageUrl(secondaryHtml);
    }

    private static Uri? ExtractBestMediaContentUrl(XElement item)
    {
        Uri? bestUri = null;
        var bestWidth = -1;

        foreach (var element in EnumerateMediaElements(item, "content"))
        {
            var medium = (string?)element.Attribute("medium");
            if (!string.IsNullOrWhiteSpace(medium)
                && !string.Equals(medium.Trim(), "image", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var mimeType = (string?)element.Attribute("type");
            if (!string.IsNullOrWhiteSpace(mimeType)
                && !mimeType.Trim().StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var urlRaw = (string?)element.Attribute("url");
            if (!NewsFeedUrlValidator.TryNormalizeHttpUri(urlRaw, out var uri) || uri is null)
            {
                continue;
            }

            // When neither medium nor type is set, accept known image extensions or untyped mrss content (e.g. derStandard).
            if (string.IsNullOrWhiteSpace(medium) && string.IsNullOrWhiteSpace(mimeType) && IsKnownNonImageUrl(uri))
            {
                continue;
            }

            var width = int.TryParse((string?)element.Attribute("width"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedWidth)
                ? parsedWidth
                : 0;

            if (bestUri is null || width > bestWidth)
            {
                bestUri = uri;
                bestWidth = width;
            }
        }

        return bestUri;
    }

    private static Uri? ExtractMediaThumbnailUrl(XElement item)
    {
        foreach (var element in EnumerateMediaElements(item, "thumbnail"))
        {
            var urlRaw = (string?)element.Attribute("url");
            if (NewsFeedUrlValidator.TryNormalizeHttpUri(urlRaw, out var uri) && uri is not null)
            {
                return uri;
            }
        }

        return null;
    }

    private static IEnumerable<XElement> EnumerateMediaElements(XElement item, string localName)
    {
        foreach (var child in item.Elements())
        {
            if (IsMediaNamespace(child.Name.Namespace))
            {
                if (string.Equals(child.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                {
                    yield return child;
                }
                else if (string.Equals(child.Name.LocalName, "group", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var nested in child.Elements())
                    {
                        if (IsMediaNamespace(nested.Name.Namespace)
                            && string.Equals(nested.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                        {
                            yield return nested;
                        }
                    }
                }
            }
        }
    }

    private static bool IsMediaNamespace(XNamespace ns) =>
        ns == MediaRssNamespace || ns == MediaRssNamespaceNoSlash;

    private static Uri? ExtractEnclosureImageUrl(XElement item, XNamespace? atomNamespace)
    {
        // RSS 2.0 <enclosure url="..." type="image/..." />
        foreach (var enclosure in item.Elements().Where(e => string.Equals(e.Name.LocalName, "enclosure", StringComparison.OrdinalIgnoreCase)))
        {
            var urlRaw = (string?)enclosure.Attribute("url");
            var mimeType = (string?)enclosure.Attribute("type");
            if (TryValidateImageEnclosure(urlRaw, mimeType, out var uri))
            {
                return uri;
            }
        }

        // Atom 1.0 <link rel="enclosure" href="..." type="image/..." />
        var linkNs = atomNamespace ?? AtomNamespace;
        foreach (var link in item.Elements(linkNs + "link"))
        {
            if (!string.Equals((string?)link.Attribute("rel"), "enclosure", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var urlRaw = (string?)link.Attribute("href");
            var mimeType = (string?)link.Attribute("type");
            if (TryValidateImageEnclosure(urlRaw, mimeType, out var uri))
            {
                return uri;
            }
        }

        return null;
    }

    private static bool TryValidateImageEnclosure(string? urlRaw, string? mimeType, out Uri? uri)
    {
        uri = null;
        if (!NewsFeedUrlValidator.TryNormalizeHttpUri(urlRaw, out var parsed) || parsed is null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(mimeType))
        {
            if (!mimeType.Trim().StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            uri = parsed;
            return true;
        }

        if (HasImageFileExtension(parsed))
        {
            uri = parsed;
            return true;
        }

        return false;
    }

    private static Uri? ExtractHtmlImageUrl(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        foreach (Match match in HtmlImgSrcRegex().Matches(html))
        {
            var rawSrc = match.Groups["dq"].Success
                ? match.Groups["dq"].Value
                : match.Groups["sq"].Success
                    ? match.Groups["sq"].Value
                    : match.Groups["uq"].Value;

            var decoded = WebUtility.HtmlDecode(rawSrc).Trim();
            if (NewsFeedUrlValidator.TryNormalizeHttpUri(decoded, out var uri) && uri is not null)
            {
                return uri;
            }
        }

        return null;
    }

    private static bool HasImageFileExtension(Uri uri)
    {
        var path = uri.AbsolutePath;
        return ImageExtensions.Any(ext => path.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsKnownNonImageUrl(Uri uri)
    {
        var path = uri.AbsolutePath;
        return path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Parses RFC 822/1123 and ISO 8601 date strings commonly emitted by RSS and Atom feeds.</summary>
    internal static DateTimeOffset? TryParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var parsed))
        {
            return parsed;
        }

        // Handle RFC 822 timezone abbreviations such as "CET", "CEST", "MEZ", "MESZ", or trailing "Z".
        var normalized = trimmed
            .Replace(" CEST", " +0200", StringComparison.Ordinal)
            .Replace(" CET", " +0100", StringComparison.Ordinal)
            .Replace(" MESZ", " +0200", StringComparison.Ordinal)
            .Replace(" MEZ", " +0100", StringComparison.Ordinal)
            .Replace(" GMT", " +0000", StringComparison.Ordinal)
            .Replace(" UTC", " +0000", StringComparison.Ordinal);

        if (normalized.EndsWith(" Z", StringComparison.Ordinal))
        {
            normalized = string.Concat(normalized.AsSpan(0, normalized.Length - 2), " +0000");
        }

        if (DateTimeOffset.TryParse(normalized, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out parsed))
        {
            return parsed;
        }

        return null;
    }

    private static string StripHtmlToPlainText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var withoutTags = HtmlTagRegex().Replace(raw, " ");
        return NormalizePlainText(withoutTags);
    }

    private static string NormalizePlainText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var decoded = WebUtility.HtmlDecode(raw);
        return WhitespaceRegex().Replace(decoded, " ").Trim();
    }

    [GeneratedRegex("<[^>]+>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(
        @"<img\b[^>]*?\bsrc\s*=\s*(?:""(?<dq>[^""]+)""|'(?<sq>[^']+)'|(?<uq>[^\s""'<>]+))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HtmlImgSrcRegex();
}
