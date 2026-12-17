namespace Erinnerfant.Services.News;

/// <summary>
/// Navigation parameter keys and builders for opening an article or news site homepage in the built-in
/// <c>NewsArticlePage</c> (issue #123).
/// </summary>
public static class NewsArticleNavigation
{
    /// <summary>Query parameter key for the HTTP(S) target URL.</summary>
    public const string UrlParameter = "url";

    /// <summary>Query parameter key for the article headline or source name.</summary>
    public const string TitleParameter = "title";

    /// <summary>Query parameter key for the news source display name.</summary>
    public const string SourceNameParameter = "sourceName";

    /// <summary>Query parameter key for the optional HTTP(S) preview image URL.</summary>
    public const string ImageUrlParameter = "imageUrl";

    /// <summary>Query parameter key for the allowed root domain override.</summary>
    public const string AllowedDomainParameter = "allowedDomain";

    /// <summary>Builds a Shell query parameter dictionary for <see cref="INavigationService.PushAsync"/>.</summary>
    public static Dictionary<string, object> BuildParameters(
        Uri url,
        string title,
        string sourceName,
        Uri? imageUrl = null,
        string? allowedDomain = null)
    {
        ArgumentNullException.ThrowIfNull(url);

        var parameters = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [UrlParameter] = url.AbsoluteUri,
            [TitleParameter] = title ?? string.Empty,
            [SourceNameParameter] = sourceName ?? string.Empty,
            [AllowedDomainParameter] = string.IsNullOrWhiteSpace(allowedDomain)
                ? NewsDomainPolicy.GetAllowedDomain(url)
                : allowedDomain.Trim().ToLowerInvariant()
        };

        if (imageUrl is not null)
        {
            parameters[ImageUrlParameter] = imageUrl.AbsoluteUri;
        }

        return parameters;
    }
}
