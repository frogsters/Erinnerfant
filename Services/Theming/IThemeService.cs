namespace Erinnerfant.Services.Theming;

/// <summary>
/// Applies the saved appearance settings to the running app.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Applies the current settings and keeps the app in sync with later changes
    /// and with the device theme. Call once at startup.
    /// </summary>
    void Initialize();
}
