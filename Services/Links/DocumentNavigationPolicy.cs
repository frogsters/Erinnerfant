namespace Erinnerfant.Services.Links;

/// <summary>
/// Decides which pages the in-app document viewer may show (issue #145): only web pages on the same host as the
/// document itself, so a link inside the page never leaves Erinnerfant or opens another app.
/// </summary>
public static class DocumentNavigationPolicy
{
    /// <summary>
    /// Returns whether <paramref name="targetUrl"/> may load inside the viewer that shows <paramref name="document"/>.
    /// </summary>
    /// <param name="targetUrl">The URL the WebView wants to open.</param>
    /// <param name="document">The document the viewer was opened with.</param>
    /// <returns>
    /// <see langword="true"/> for <c>about:blank</c> and for HTTP(S) addresses on the document's host; <see langword="false"/>
    /// for every other host, scheme (<c>mailto:</c>, <c>tel:</c>, <c>intent:</c>, …) or invalid address.
    /// </returns>
    public static bool IsAllowed(string? targetUrl, Uri document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (string.IsNullOrWhiteSpace(targetUrl))
        {
            return false;
        }

        if (string.Equals(targetUrl.Trim(), "about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return Uri.TryCreate(targetUrl.Trim(), UriKind.Absolute, out var target) && IsAllowed(target, document);
    }

    /// <summary>Returns whether <paramref name="target"/> is an HTTP(S) address on the same host as <paramref name="document"/>.</summary>
    public static bool IsAllowed(Uri? target, Uri document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (target is null || !target.IsAbsoluteUri)
        {
            return false;
        }

        if (target.Scheme != Uri.UriSchemeHttps && target.Scheme != Uri.UriSchemeHttp)
        {
            return false;
        }

        return string.Equals(NormalizeHost(target.Host), NormalizeHost(document.Host), StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeHost(string host) =>
        host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
}
