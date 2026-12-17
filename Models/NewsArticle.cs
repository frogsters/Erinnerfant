namespace Erinnerfant.Models;

/// <summary>
/// A single news item parsed from an RSS or Atom feed (issue #120), with an optional preview image (issue #123).
/// </summary>
/// <param name="Title">Original article headline from the feed, preserved unchanged.</param>
/// <param name="Subtitle">Plain-text subtitle or teaser from the feed, or empty if absent.</param>
/// <param name="Link">Direct original article URL without any redirect.</param>
/// <param name="PublishedAt">Publication timestamp from the feed, if provided.</param>
/// <param name="SourceId">Identifier of the <see cref="NewsSource"/> this article came from.</param>
/// <param name="SourceName">Display name of the source.</param>
/// <param name="AttributionText">Required source attribution text shown with the article.</param>
/// <param name="ImageUrl">Optional HTTP(S) preview image URL extracted from the feed item, or <see langword="null"/> if absent.</param>
public sealed record NewsArticle(
    string Title,
    string Subtitle,
    Uri Link,
    DateTimeOffset? PublishedAt,
    string SourceId,
    string SourceName,
    string AttributionText,
    Uri? ImageUrl = null);
