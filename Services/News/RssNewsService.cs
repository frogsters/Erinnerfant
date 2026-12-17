using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.News;

/// <summary>
/// Fetches enabled RSS/RDF/Atom feeds via HTTP and aggregates their articles (issue #120).
/// </summary>
public sealed class RssNewsService : INewsService
{
    private readonly HttpClient _httpClient;
    private readonly INewsSettingsService _settings;
    private readonly ILogger<RssNewsService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RssNewsService"/> class.
    /// </summary>
    public RssNewsService(HttpClient httpClient, INewsSettingsService settings, ILogger<RssNewsService> logger)
    {
        _httpClient = httpClient;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<NewsFeedLoadResult> LoadArticlesAsync(int maxArticlesPerSource = 15, CancellationToken cancellationToken = default)
    {
        var enabled = _settings.GetEnabledSources();
        if (enabled.Count == 0)
        {
            return new NewsFeedLoadResult([], []);
        }

        var tasks = enabled.Select(source => FetchSourceAsync(source, maxArticlesPerSource, cancellationToken));
        var results = await Task.WhenAll(tasks);

        var articles = new List<NewsArticle>();
        var seenLinks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var failed = new List<string>();

        foreach (var (source, items, succeeded) in results)
        {
            if (!succeeded)
            {
                failed.Add(source.Name);
                continue;
            }

            foreach (var item in items)
            {
                if (seenLinks.Add(item.Link.AbsoluteUri))
                {
                    articles.Add(item);
                }
            }
        }

        articles.Sort((a, b) =>
        {
            if (a.PublishedAt.HasValue && b.PublishedAt.HasValue)
            {
                return b.PublishedAt.Value.CompareTo(a.PublishedAt.Value);
            }

            if (a.PublishedAt.HasValue)
            {
                return -1;
            }

            if (b.PublishedAt.HasValue)
            {
                return 1;
            }

            return 0;
        });

        return new NewsFeedLoadResult(articles, failed);
    }

    private async Task<(NewsSource Source, IReadOnlyList<NewsArticle> Articles, bool Succeeded)> FetchSourceAsync(
        NewsSource source,
        int maxArticlesPerSource,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, source.FeedUrl);
            request.Headers.UserAgent.ParseAdd("Erinnerfant/1.0");
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var xml = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = NewsFeedParser.Parse(xml, source, maxArticlesPerSource);
            return (source, parsed, true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load news feed '{SourceName}' from {FeedUrl}", source.Name, source.FeedUrl);
            return (source, [], false);
        }
    }
}
