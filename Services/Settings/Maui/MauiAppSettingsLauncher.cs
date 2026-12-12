using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="IAppSettingsLauncher"/> on <see cref="AppInfo.ShowSettingsUI"/>.</summary>
public sealed class MauiAppSettingsLauncher : IAppSettingsLauncher
{
    private readonly ILogger<MauiAppSettingsLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiAppSettingsLauncher"/> class.
    /// </summary>
    public MauiAppSettingsLauncher(ILogger<MauiAppSettingsLauncher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> OpenAsync()
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(AppInfo.Current.ShowSettingsUI);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opening the app settings failed");
            return false;
        }
    }
}
