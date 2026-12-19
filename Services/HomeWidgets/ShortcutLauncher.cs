using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Links;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="IShortcutLauncher"/> routing URL shortcuts to <see cref="IWebLinkLauncher"/>
/// or, when kiosk screen pinning is active, to the in-app <c>WebShortcutPage</c> (issue #160).
/// </summary>
public sealed class ShortcutLauncher : IShortcutLauncher
{
    /// <summary>Navigation query parameter key for the target URL.</summary>
    public const string UrlParameter = "url";

    /// <summary>Navigation query parameter key for the shortcut title.</summary>
    public const string TitleParameter = "title";

    private readonly IKioskService _kiosk;
    private readonly IWebLinkLauncher _webLinks;
    private readonly INavigationService _navigation;
    private readonly ILogger<ShortcutLauncher> _logger;

    /// <summary>Initializes a new instance of the <see cref="ShortcutLauncher"/> class.</summary>
    public ShortcutLauncher(
        IKioskService kiosk,
        IWebLinkLauncher webLinks,
        INavigationService navigation,
        ILogger<ShortcutLauncher> logger)
    {
        _kiosk = kiosk ?? throw new ArgumentNullException(nameof(kiosk));
        _webLinks = webLinks ?? throw new ArgumentNullException(nameof(webLinks));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<bool> OpenUrlAsync(string? rawUrl, string? title)
    {
        if (!ShortcutUrlValidator.TryNormalize(rawUrl, out var uri) || uri is null)
        {
            _logger.LogWarning("Refusing to open invalid shortcut URL: {Url}", rawUrl);
            return false;
        }

        if (_kiosk.IsActive)
        {
            try
            {
                var parameters = new Dictionary<string, object>
                {
                    [UrlParameter] = uri.AbsoluteUri,
                    [TitleParameter] = string.IsNullOrWhiteSpace(title)
                        ? AppResources.WebShortcutTitleFallback
                        : title.Trim()
                };
                await _navigation.PushAsync(Routes.WebShortcut, parameters);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Opening in-app web shortcut {Uri} failed", uri);
                return false;
            }
        }

        return await _webLinks.OpenAsync(uri);
    }
}
