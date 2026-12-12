namespace Erinnerfant.Services.Settings;

/// <summary>Opens the system page of this app (App-Info), where permissions and restricted settings are released (issue #51).</summary>
public interface IAppSettingsLauncher
{
    /// <summary>Opens the app's system settings. Never throws.</summary>
    /// <returns><c>true</c> if the page was opened.</returns>
    Task<bool> OpenAsync();
}
