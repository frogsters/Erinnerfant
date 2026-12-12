using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Core.Platform;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// <see cref="ISystemBarService"/> for platforms other than Android, backed by the CommunityToolkit status bar API.
/// </summary>
public sealed class ToolkitSystemBarService : ISystemBarService
{
    private readonly ILogger<ToolkitSystemBarService> _logger;
    private SystemBarAppearance? _appearance;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolkitSystemBarService"/> class.
    /// </summary>
    public ToolkitSystemBarService(ILogger<ToolkitSystemBarService> logger)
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
        if (_appearance is not { } appearance)
        {
            return;
        }

        try
        {
            StatusBar.SetColor(Color.FromRgb(appearance.Background.R, appearance.Background.G, appearance.Background.B));
            StatusBar.SetStyle(appearance.IsDark ? StatusBarStyle.LightContent : StatusBarStyle.DarkContent);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not update the status bar");
        }
    }
}
