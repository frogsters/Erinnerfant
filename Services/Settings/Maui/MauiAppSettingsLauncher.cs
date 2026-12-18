using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="IAppSettingsLauncher"/> on <see cref="AppInfo.ShowSettingsUI"/>.</summary>
public sealed class MauiAppSettingsLauncher : IAppSettingsLauncher
{
    private readonly IExternalSystemUiGuard _externalUi;
    private readonly ILogger<MauiAppSettingsLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiAppSettingsLauncher"/> class.
    /// </summary>
    public MauiAppSettingsLauncher(IExternalSystemUiGuard externalUi, ILogger<MauiAppSettingsLauncher> logger)
    {
        _externalUi = externalUi;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> OpenAsync()
    {
        try
        {
            // Returning from the app info page must lead back to the settings page that opened it (issue #150).
            _externalUi.Begin();
            await MainThread.InvokeOnMainThreadAsync(AppInfo.Current.ShowSettingsUI);
            return true;
        }
        catch (Exception ex)
        {
            _externalUi.End();
            _logger.LogWarning(ex, "Opening the app settings failed");
            return false;
        }
    }
}
