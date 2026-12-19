using System.Text.RegularExpressions;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Result of parsing text shared from an external Android browser or app (issue #161).
/// </summary>
/// <param name="IsValid">True when a valid <c>http</c> or <c>https</c> URL was extracted.</param>
/// <param name="Uri">The normalized web URL when <paramref name="IsValid"/> is true; otherwise <c>null</c>.</param>
/// <param name="SuggestedTitle">A clean default title derived from the subject, surrounding text or host name.</param>
/// <param name="HasNonHttpScheme">True when no valid web URL was found, but a disallowed URI scheme (e.g. <c>javascript:</c> or <c>file:</c>) was present.</param>
public sealed record SharedLinkParseResult(
    bool IsValid,
    Uri? Uri,
    string SuggestedTitle,
    bool HasNonHttpScheme = false);

/// <summary>
/// Pure, testable parser that extracts a safe <c>http</c>/<c>https</c> URL and a readable shortcut title
/// from Android <c>ACTION_SEND</c> plain-text shares and in-app WebView pages (issue #161).
/// </summary>
public static partial class SharedLinkParser
{
    private const int MaxSuggestedTitleLength = 80;

    private static readonly char[] TrailingUrlTrimChars =
        ['.', ',', ';', '!', '?', ':', ']', '}', '>', '"', '\'', '»', '«', '”', '„'];

    private static readonly char[] TitleEdgeTrimChars =
        [' ', '\t', '\r', '\n', '-', '–', '—', ':', '|', '•', '·', '/', '"', '\'', '„', '“', '”', '«', '»', '(', ')'];

    [GeneratedRegex(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HttpUrlRegex();

    [GeneratedRegex(@"\b(?<scheme>[a-zA-Z][a-zA-Z0-9+\-.]*):[^\s]+", RegexOptions.CultureInvariant)]
    private static partial Regex AnySchemeRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Extracts the first valid <c>http</c>/<c>https</c> URL and derives a suggested title from shared text and subject.
    /// Rejects non-http/https schemes such as <c>javascript:</c>, <c>file:</c>, or <c>content:</c>.
    /// </summary>
    public static SharedLinkParseResult Parse(string? sharedText, string? sharedSubject = null)
    {
        if (string.IsNullOrWhiteSpace(sharedText))
        {
            return new SharedLinkParseResult(false, null, string.Empty, HasNonHttpScheme: false);
        }

        var text = sharedText.Trim();
        foreach (Match match in HttpUrlRegex().Matches(text))
        {
            var rawCandidate = TrimTrailingUrlPunctuation(match.Value);
            if (!ShortcutUrlValidator.TryNormalize(rawCandidate, out var uri) || uri is null)
            {
                continue;
            }

            var title = DeriveTitle(sharedSubject, text, match.Index, match.Length, rawCandidate, uri);
            return new SharedLinkParseResult(true, uri, title, HasNonHttpScheme: false);
        }

        // Check if a disallowed scheme was shared (for example javascript:, file:, content:, mailto:).
        var hasDisallowedScheme = false;
        foreach (Match schemeMatch in AnySchemeRegex().Matches(text))
        {
            var scheme = schemeMatch.Groups["scheme"].Value;
            if (!scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                hasDisallowedScheme = true;
                break;
            }
        }

        return new SharedLinkParseResult(false, null, string.Empty, HasNonHttpScheme: hasDisallowedScheme);
    }

    /// <summary>
    /// Derives a clean shortcut title from a candidate page title (such as <c>document.title</c>) and its URL,
    /// falling back to the cleaned host name when the candidate is empty or identical to the URL.
    /// </summary>
    public static string SuggestTitle(string? candidateTitle, Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        var cleaned = CleanTitleCandidate(candidateTitle);
        if (!string.IsNullOrWhiteSpace(cleaned) && !LooksLikeSameUrl(cleaned, uri.AbsoluteUri, uri))
        {
            return Truncate(cleaned, MaxSuggestedTitleLength);
        }

        return CleanHostName(uri);
    }

    /// <summary>
    /// Returns a readable host name for <paramref name="uri"/> with a leading <c>www.</c> prefix removed.
    /// </summary>
    public static string CleanHostName(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var host = uri.Host;
        if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && host.Length > 4)
        {
            host = host[4..];
        }

        return host;
    }

    private static string DeriveTitle(
        string? sharedSubject,
        string fullText,
        int matchIndex,
        int matchLength,
        string rawMatchedUrl,
        Uri uri)
    {
        var subject = CleanTitleCandidate(sharedSubject);
        if (!string.IsNullOrWhiteSpace(subject) && !LooksLikeSameUrl(subject, rawMatchedUrl, uri))
        {
            return Truncate(subject, MaxSuggestedTitleLength);
        }

        var before = fullText[..matchIndex];
        var after = fullText[(matchIndex + matchLength)..];
        var surrounding = CleanTitleCandidate($"{before} {after}");
        if (!string.IsNullOrWhiteSpace(surrounding) && !LooksLikeSameUrl(surrounding, rawMatchedUrl, uri))
        {
            return Truncate(surrounding, MaxSuggestedTitleLength);
        }

        return CleanHostName(uri);
    }

    private static string TrimTrailingUrlPunctuation(string candidate)
    {
        var value = candidate.Trim();
        while (value.Length > 0)
        {
            var last = value[^1];
            if (Array.IndexOf(TrailingUrlTrimChars, last) >= 0)
            {
                value = value[..^1];
                continue;
            }

            if (last == ')')
            {
                var openCount = value.Count(c => c == '(');
                var closeCount = value.Count(c => c == ')');
                if (closeCount > openCount)
                {
                    value = value[..^1];
                    continue;
                }
            }

            break;
        }

        return value;
    }

    private static string CleanTitleCandidate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var collapsed = WhitespaceRegex().Replace(raw.Trim(), " ");
        return collapsed.Trim(TitleEdgeTrimChars);
    }

    private static bool LooksLikeSameUrl(string candidate, string rawUrl, Uri uri)
    {
        var normalizedCandidate = candidate.Trim().TrimEnd('/');
        if (normalizedCandidate.Equals(rawUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
            || normalizedCandidate.Equals(uri.AbsoluteUri.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (ShortcutUrlValidator.TryNormalize(candidate, out var candidateUri) && candidateUri is not null)
        {
            return string.Equals(
                candidateUri.AbsoluteUri.TrimEnd('/'),
                uri.AbsoluteUri.TrimEnd('/'),
                StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        return value[..(maxLength - 1)].TrimEnd() + "…";
    }
}
