using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Links.Maui;

/// <summary>
/// <see cref="IWebLinkLauncher"/> backed by MAUI <see cref="IBrowser"/>: the page opens in the system preferred browser
/// view. A pinned kiosk mode is paused first, as for the map and the phone app.
/// </summary>
public sealed class MauiWebLinkLauncher : IWebLinkLauncher
{
    private readonly IBrowser _browser;
    private readonly IKioskService _kiosk;
    private readonly ILogger<MauiWebLinkLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiWebLinkLauncher"/> class.
    /// </summary>
    public MauiWebLinkLauncher(IBrowser browser, IKioskService kiosk, ILogger<MauiWebLinkLauncher> logger)
    {
        _browser = browser;
        _kiosk = kiosk;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> OpenAsync(Uri uri)
    {
        try
        {
            _kiosk.PrepareForExternalApp();
            var opened = await _browser.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
            if (!opened)
            {
                _logger.LogWarning("No browser opened {Uri}", uri);
            }

            return opened;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opening {Uri} failed", uri);
            return false;
        }
    }
}
