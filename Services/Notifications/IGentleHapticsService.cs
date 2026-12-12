namespace Erinnerfant.Services.Notifications;

/// <summary>A short, soft vibration that accompanies gentle impulses (issue #37).</summary>
public interface IGentleHapticsService
{
    /// <summary>Performs one gentle tap; never throws and does nothing where the device cannot vibrate.</summary>
    void PerformGentleTap();
}

/// <summary>The <see cref="IGentleHapticsService"/> of platforms and tests without haptics.</summary>
public sealed class UnsupportedGentleHapticsService : IGentleHapticsService
{
    /// <inheritdoc />
    public void PerformGentleTap()
    {
    }
}
