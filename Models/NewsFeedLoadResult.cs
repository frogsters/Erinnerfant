namespace Erinnerfant.Models;

/// <summary>
/// Result of loading articles across all enabled news sources (issue #120).
/// </summary>
/// <param name="Articles">Merged articles sorted newest first.</param>
/// <param name="FailedSourceNames">Display names of enabled sources that could not be fetched or parsed.</param>
public sealed record NewsFeedLoadResult(
    IReadOnlyList<NewsArticle> Articles,
    IReadOnlyList<string> FailedSourceNames);
