using Erinnerfant.Services.News;

namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="NewsArticleViewModel"/>, kept apart to keep the rest MAUI-free (issue #123).</summary>
public sealed partial class NewsArticleViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(NewsArticleNavigation.UrlParameter, out var urlObj)
            || urlObj is not string rawUrl
            || !NewsFeedUrlValidator.TryNormalizeHttpUri(rawUrl, out var url)
            || url is null)
        {
            HasLoadError = true;
            IsLoading = false;
            return;
        }

        var title = query.TryGetValue(NewsArticleNavigation.TitleParameter, out var t) ? t as string : null;
        var sourceName = query.TryGetValue(NewsArticleNavigation.SourceNameParameter, out var s) ? s as string : null;
        var allowedDomain = query.TryGetValue(NewsArticleNavigation.AllowedDomainParameter, out var d) ? d as string : null;

        Uri? imageUri = null;
        if (query.TryGetValue(NewsArticleNavigation.ImageUrlParameter, out var img)
            && img is string rawImg
            && NewsFeedUrlValidator.TryNormalizeHttpUri(rawImg, out var parsedImg))
        {
            imageUri = parsedImg;
        }

        Initialize(url, title, sourceName, imageUri, allowedDomain);
    }
}
