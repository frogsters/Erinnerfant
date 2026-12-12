namespace Erinnerfant.Services.Theming;

/// <summary>Colors of the status and navigation bars.</summary>
/// <param name="Background">Bar background where the platform still draws one (Android 11–14).</param>
/// <param name="IsDark">Whether the app shows a dark palette, so the bars need light icons.</param>
/// <param name="Foreground">Text and icons drawn by the app into the status bar, e.g. the kiosk status bar.</param>
/// <param name="Warning">Warnings drawn by the app into the status bar, e.g. a low battery.</param>
public sealed record SystemBarAppearance(RgbColor Background, bool IsDark, RgbColor Foreground, RgbColor Warning);

/// <summary>
/// Keeps the system bars (status bar, navigation / gesture bar) in sync with the active palette.
/// </summary>
public interface ISystemBarService
{
    /// <summary>Raised on the UI thread after a new appearance was applied.</summary>
    event EventHandler? AppearanceChanged;

    /// <summary>Gets the last applied appearance, or <c>null</c> before the theme was applied.</summary>
    SystemBarAppearance? Appearance { get; }

    /// <summary>Applies <paramref name="appearance"/> now, or as soon as a window exists.</summary>
    void Apply(SystemBarAppearance appearance);

    /// <summary>Applies the last appearance again, e.g. after the host window was recreated.</summary>
    void Reapply();
}
