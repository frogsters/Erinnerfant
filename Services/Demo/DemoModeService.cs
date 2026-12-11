using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Demo;

/// <summary>
/// Default <see cref="IDemoModeService"/> following <see cref="Models.AppSettings.DemoMode"/>.
/// </summary>
public sealed class DemoModeService : IDemoModeService
{
    private readonly ISettingsService _settings;
    private readonly ILogger<DemoModeService> _logger;
    private bool _isEnabled;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoModeService"/> class.
    /// </summary>
    public DemoModeService(ISettingsService settings, ILogger<DemoModeService> logger)
    {
        _settings = settings;
        _logger = logger;
        _isEnabled = settings.Current.DemoMode;
        _settings.Changed += OnSettingsChanged;
    }

    /// <inheritdoc />
    public event EventHandler<bool>? Changed;

    /// <inheritdoc />
    public bool IsEnabled => _settings.Current.DemoMode;

    private void OnSettingsChanged(object? sender, Models.AppSettings settings)
    {
        if (settings.DemoMode == _isEnabled)
        {
            return;
        }

        _isEnabled = settings.DemoMode;
        _logger.LogInformation("Demo mode switched {State}", _isEnabled ? "on" : "off");
        Changed?.Invoke(this, _isEnabled);
    }
}
