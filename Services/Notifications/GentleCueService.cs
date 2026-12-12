using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Notifications;

/// <summary>Default <see cref="IGentleCueService"/> on <see cref="IAppTonePlayer"/> and <see cref="IGentleHapticsService"/>.</summary>
public sealed class GentleCueService : IGentleCueService
{
    private readonly IAppTonePlayer _tones;
    private readonly IGentleHapticsService _haptics;
    private readonly ISettingsService _settings;
    private readonly ILogger<GentleCueService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GentleCueService"/> class.
    /// </summary>
    public GentleCueService(IAppTonePlayer tones, IGentleHapticsService haptics, ISettingsService settings, ILogger<GentleCueService> logger)
    {
        _tones = tones;
        _haptics = haptics;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> PlayAsync(bool withSound, CancellationToken cancellationToken = default)
    {
        var played = false;
        try
        {
            if (_settings.Current.GentleHaptics)
            {
                _haptics.PerformGentleTap();
                played = true;
            }

            if (withSound)
            {
                played |= await _tones.PlaySoftChimeAsync(cancellationToken).ConfigureAwait(false) == AppTonePlayResult.Played;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Playing the gentle cue failed");
        }

        return played;
    }
}
