using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Loads and aggregates articles from all currently enabled news sources (issue #120).
/// </summary>
public interface INewsService
{
    /// <summary>
    /// Fetches and parses all enabled feeds concurrently and returns the merged articles sorted newest first.
    /// </summary>
    Task<NewsFeedLoadResult> LoadArticlesAsync(int maxArticlesPerSource = 15, CancellationToken cancellationToken = default);
}
