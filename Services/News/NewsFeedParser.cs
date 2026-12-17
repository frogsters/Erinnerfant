using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Parses RSS 2.0, RSS 1.0 (RDF, e.g. ORF.at), and Atom 1.0 feeds into <see cref="NewsArticle"/> items while
/// preserving headline, subtitle text, publication date, and direct original article URL (issue #120).
/// </summary>
public static partial class NewsFeedParser
{
    private static readonly XNamespace RdfNamespace = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XNamespace Rss10Namespace = "http://purl.org/rss/1.0/";
    private static readonly XNamespace DublinCoreNamespace = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace AtomNamespace = "http://www.w3.org/2005/Atom";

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

            var subtitle = StripHtmlToPlainText(item.Element("description")?.Value);
            var dateRaw = item.Element("pubDate")?.Value ?? item.Element(DublinCoreNamespace + "date")?.Value;
            var publishedAt = TryParseDate(dateRaw);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText));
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
            var subtitle = StripHtmlToPlainText(descriptionRaw);
            var dateRaw = item.Element(DublinCoreNamespace + "date")?.Value;
            var publishedAt = TryParseDate(dateRaw);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText));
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
                ?? entry.Elements(ns + "link").FirstOrDefault(e => !string.IsNullOrWhiteSpace((string?)e.Attribute("href")));

            var linkRaw = (string?)linkElement?.Attribute("href");
            if (string.IsNullOrEmpty(title) || !NewsFeedUrlValidator.TryNormalizeHttpUri(linkRaw, out var link) || link is null)
            {
                continue;
            }

            var subtitleRaw = entry.Element(ns + "summary")?.Value ?? entry.Element(ns + "content")?.Value;
            var subtitle = StripHtmlToPlainText(subtitleRaw);
            var dateRaw = entry.Element(ns + "published")?.Value ?? entry.Element(ns + "updated")?.Value;
            var publishedAt = TryParseDate(dateRaw);

            result.Add(new NewsArticle(
                title,
                subtitle,
                link,
                publishedAt,
                source.Id,
                source.Name,
                source.AttributionText));
        }

        return result;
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
}
