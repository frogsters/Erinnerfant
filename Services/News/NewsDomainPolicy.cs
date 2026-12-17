using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Decision taken when the built-in article WebView is about to navigate to a URL (issue #123).
/// </summary>
public enum NewsWebNavigationDecision
{
    /// <summary>The target belongs to the source's domain (or a subdomain) and loads inside the WebView.</summary>
    AllowInWebView,

    /// <summary>The target is an external HTTP(S) domain and external apps are currently allowed.</summary>
    OpenExternally,

    /// <summary>The target is either non-HTTP(S) or an external domain while kiosk mode blocks external apps.</summary>
    Block
}

/// <summary>
/// Pure domain-restriction rules for the built-in news article view (issue #123):
/// keeps navigation on the source's domain and its subdomains, and either opens external links via the system
/// browser or blocks them when kiosk mode forbids external apps.
/// </summary>
public static class NewsDomainPolicy
{
    /// <summary>
    /// Computes the allowed root domain for a news source or article URI (e.g. <c>www.derstandard.at</c> becomes
    /// <c>derstandard.at</c>, allowing <c>derstandard.at</c>, <c>www.derstandard.at</c>, and subdomains).
    /// </summary>
    public static string GetAllowedDomain(Uri sourceUri)
    {
        ArgumentNullException.ThrowIfNull(sourceUri);
        var host = sourceUri.Host.Trim().TrimEnd('.').ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal) && host.IndexOf('.', 4) > 0)
        {
            return host[4..];
        }

        return host;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="targetUri"/> is an HTTP(S) URI whose host equals
    /// <paramref name="allowedDomain"/> or is a subdomain of it.
    /// </summary>
    public static bool IsAllowedNavigation(Uri? targetUri, string? allowedDomain)
    {
        if (targetUri is null || string.IsNullOrWhiteSpace(allowedDomain))
        {
            return false;
        }

        if (targetUri.Scheme != Uri.UriSchemeHttps && targetUri.Scheme != Uri.UriSchemeHttp)
        {
            return false;
        }

        var normalizedAllowed = allowedDomain.Trim().TrimEnd('.').ToLowerInvariant();
        var targetHost = targetUri.Host.Trim().TrimEnd('.').ToLowerInvariant();
        if (string.IsNullOrEmpty(targetHost) || string.IsNullOrEmpty(normalizedAllowed))
        {
            return false;
        }

        return string.Equals(targetHost, normalizedAllowed, StringComparison.Ordinal)
            || targetHost.EndsWith("." + normalizedAllowed, StringComparison.Ordinal);
    }

    /// <summary>
    /// Decides whether <paramref name="targetUri"/> should load inside the built-in WebView, open externally,
    /// or be blocked (e.g. in kiosk mode or for unsafe URI schemes).
    /// </summary>
    public static NewsWebNavigationDecision EvaluateNavigation(
        Uri? targetUri,
        string? allowedDomain,
        bool areExternalAppsAllowed)
    {
        if (targetUri is null)
        {
            return NewsWebNavigationDecision.Block;
        }

        if (targetUri.Scheme != Uri.UriSchemeHttps && targetUri.Scheme != Uri.UriSchemeHttp)
        {
            return NewsWebNavigationDecision.Block;
        }

        if (IsAllowedNavigation(targetUri, allowedDomain))
        {
            return NewsWebNavigationDecision.AllowInWebView;
        }

        return areExternalAppsAllowed
            ? NewsWebNavigationDecision.OpenExternally
            : NewsWebNavigationDecision.Block;
    }
}

/// <summary>
/// Maps the app's <see cref="TextScale"/> and user +/- adjustments to a safe Android WebView text zoom percentage
/// (issue #123).
/// </summary>
public static class NewsArticleTextZoom
{
    /// <summary>Minimum allowed text zoom percentage.</summary>
    public const int MinZoomPercent = 80;

    /// <summary>Maximum allowed text zoom percentage.</summary>
    public const int MaxZoomPercent = 200;

    /// <summary>Step size when tapping A− or A+.</summary>
    public const int StepPercent = 15;

    /// <summary>Maps the configured app <see cref="TextScale"/> tier to the initial WebView text zoom percentage.</summary>
    public static int FromTextScale(TextScale scale) => scale switch
    {
        TextScale.ExtraSmall => 85,
        TextScale.Small => 90,
        TextScale.Large => 120,
        TextScale.ExtraLarge => 140,
        _ => 100
    };

    /// <summary>Clamps <paramref name="percent"/> to [<see cref="MinZoomPercent"/>, <see cref="MaxZoomPercent"/>].</summary>
    public static int Clamp(int percent) => Math.Clamp(percent, MinZoomPercent, MaxZoomPercent);

    /// <summary>Increases the zoom by <see cref="StepPercent"/> up to <see cref="MaxZoomPercent"/>.</summary>
    public static int StepUp(int currentPercent) => Clamp(currentPercent + StepPercent);

    /// <summary>Decreases the zoom by <see cref="StepPercent"/> down to <see cref="MinZoomPercent"/>.</summary>
    public static int StepDown(int currentPercent) => Clamp(currentPercent - StepPercent);
}
