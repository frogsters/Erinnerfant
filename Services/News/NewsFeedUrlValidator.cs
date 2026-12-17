namespace Erinnerfant.Services.News;

/// <summary>
/// Validates RSS/Atom feed URLs and article links so only safe absolute HTTP(S) addresses are accepted (issue #120).
/// </summary>
public static class NewsFeedUrlValidator
{
    /// <summary>
    /// Attempts to parse <paramref name="rawUrl"/> as an absolute <c>http://</c> or <c>https://</c> URI with a host.
    /// </summary>
    public static bool TryNormalizeHttpUri(string? rawUrl, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return false;
        }

        var trimmed = rawUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if ((parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp)
            || string.IsNullOrWhiteSpace(parsed.Host))
        {
            return false;
        }

        uri = parsed;
        return true;
    }
}
