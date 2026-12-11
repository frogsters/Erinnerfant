namespace Erinnerfant.Services.Theming;

/// <summary>
/// Applies the saved appearance settings and the system appearance (dark mode, Material You colors,
/// accessibility) to the running app.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Applies the current settings and keeps the app in sync with later changes
    /// and with the device theme. Call once at startup.
    /// </summary>
    void Initialize();

    /// <summary>
    /// Reads the system appearance again (wallpaper colors, font scale, contrast) and re-applies the theme
    /// if anything changed. Called when the app returns to the foreground or the configuration changes.
    /// </summary>
    void Refresh();
}
