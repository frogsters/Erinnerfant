namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Validates and normalizes caregiver-entered web URLs for start-page shortcuts (issue #160).
/// Only <c>http</c> and <c>https</c> web addresses are accepted; unsafe schemes such as <c>javascript:</c>,
/// <c>file:</c> or <c>data:</c> are rejected.
/// </summary>
public static class ShortcutUrlValidator
{
    /// <summary>
    /// Attempts to normalize <paramref name="raw"/> into an absolute <c>http</c> or <c>https</c> <see cref="Uri"/>.
    /// Prepends <c>https://</c> when the user omitted the scheme.
    /// </summary>
    /// <param name="raw">The raw address entered by the caregiver.</param>
    /// <param name="normalizedUri">The validated absolute URI on success.</param>
    /// <returns><c>true</c> if <paramref name="raw"/> is a valid web address; otherwise <c>false</c>.</returns>
    public static bool TryNormalize(string? raw, out Uri? normalizedUri)
    {
        normalizedUri = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var trimmed = raw.Trim();
        if (trimmed.Any(char.IsWhiteSpace))
        {
            return false;
        }

        string candidate;
        if (trimmed.Contains("://", StringComparison.Ordinal))
        {
            candidate = trimmed;
        }
        else if (HasExplicitSchemePrefix(trimmed))
        {
            // Explicit non-http scheme like "javascript:alert(1)", "file:/etc/passwd", "mailto:a@b.de" -> reject.
            return false;
        }
        else
        {
            candidate = "https://" + trimmed;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        var isValidHost = uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6
            || (uri.Host.Contains('.', StringComparison.Ordinal)
                && !uri.Host.StartsWith('.')
                && !uri.Host.EndsWith('.')
                && !uri.Host.Contains("..", StringComparison.Ordinal));

        if (!isValidHost)
        {
            return false;
        }

        normalizedUri = uri;
        return true;
    }

    private static bool HasExplicitSchemePrefix(string value)
    {
        var colonIndex = value.IndexOf(':');
        if (colonIndex <= 0)
        {
            return false;
        }

        // A colon after a slash or before a port number (e.g. "example.com:8080") is not a scheme prefix.
        var slashIndex = value.IndexOf('/');
        if (slashIndex >= 0 && slashIndex < colonIndex)
        {
            return false;
        }

        var beforeColon = value[..colonIndex];
        if (beforeColon.Contains('.', StringComparison.Ordinal))
        {
            return false;
        }

        return char.IsLetter(beforeColon[0])
            && beforeColon.All(c => char.IsLetterOrDigit(c) || c is '+' or '-' or '.');
    }
}
