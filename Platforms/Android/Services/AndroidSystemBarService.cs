using AndroidX.Core.View;
using Erinnerfant.Services.Theming;
using Microsoft.Extensions.Logging;
using AndroidColor = Android.Graphics.Color;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Synchronizes the edge-to-edge system bars with the active palette: icons are switched through
/// <see cref="WindowInsetsControllerCompat"/> whenever light and dark change. Android 11–14 still paint a bar
/// background, which gets the page color so header and gesture bar blend in; Android 15+ always draws the
/// bars transparently over the page.
/// </summary>
public sealed class AndroidSystemBarService : ISystemBarService
{
    private readonly ILogger<AndroidSystemBarService> _logger;
    private SystemBarAppearance? _appearance;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidSystemBarService"/> class.
    /// </summary>
    public AndroidSystemBarService(ILogger<AndroidSystemBarService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? AppearanceChanged;

    /// <inheritdoc />
    public SystemBarAppearance? Appearance => _appearance;

    /// <inheritdoc />
    public void Apply(SystemBarAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        _appearance = appearance;
        Reapply();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Reapply()
    {
        // The theme is applied in the App constructor, before the activity exists; MainActivity calls Reapply.
        if (_appearance is not { } appearance || Platform.CurrentActivity?.Window is not { } window)
        {
            return;
        }

        try
        {
            if (WindowCompat.GetInsetsController(window, window.DecorView) is { } controller)
            {
                controller.AppearanceLightStatusBars = !appearance.IsDark;
                controller.AppearanceLightNavigationBars = !appearance.IsDark;
            }

            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            {
                var background = new AndroidColor(appearance.Background.R, appearance.Background.G, appearance.Background.B);
                window.SetStatusBarColor(background);
                window.SetNavigationBarColor(background);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not update the system bars");
        }
    }
}
