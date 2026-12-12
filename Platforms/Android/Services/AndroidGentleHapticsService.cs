using Erinnerfant.Services.Notifications;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// <see cref="IGentleHapticsService"/> on Android: the short system click of <see cref="IHapticFeedback"/>, much softer
/// than the notification vibration (issue #37).
/// </summary>
public sealed class AndroidGentleHapticsService : IGentleHapticsService
{
    private readonly IHapticFeedback _haptics;
    private readonly ILogger<AndroidGentleHapticsService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidGentleHapticsService"/> class.
    /// </summary>
    public AndroidGentleHapticsService(IHapticFeedback haptics, ILogger<AndroidGentleHapticsService> logger)
    {
        _haptics = haptics;
        _logger = logger;
    }

    /// <inheritdoc />
    public void PerformGentleTap()
    {
        try
        {
            if (_haptics.IsSupported)
            {
                _haptics.Perform(HapticFeedbackType.Click);
            }
        }
        catch (Exception ex)
        {
            // Without a visible activity there is nothing to vibrate with; the impulse still works without it.
            _logger.LogDebug(ex, "Gentle haptic feedback was not possible");
        }
    }
}
