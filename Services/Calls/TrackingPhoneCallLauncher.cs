using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="IPhoneCallLauncher"/> decorator reporting every call started from Erinnerfant to the <see cref="ICallTracker"/>
/// (issue #69), so calls from the contact tiles are noted even without the call screening role.
/// </summary>
public sealed class TrackingPhoneCallLauncher : IPhoneCallLauncher
{
    private readonly IPhoneCallLauncher _inner;
    private readonly ICallTracker _tracker;
    private readonly ILogger<TrackingPhoneCallLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrackingPhoneCallLauncher"/> class.
    /// </summary>
    public TrackingPhoneCallLauncher(IPhoneCallLauncher inner, ICallTracker tracker, ILogger<TrackingPhoneCallLauncher> logger)
    {
        _inner = inner;
        _tracker = tracker;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> CallAsync(string phoneNumber)
    {
        // Reported before dialing: the phone goes off hook right after the call starts.
        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            await _tracker.OnInAppCallStartedAsync(phoneNumber);
        }

        var started = await _inner.CallAsync(phoneNumber);
        if (!started)
        {
            _logger.LogDebug("The call was not started; the in-app report expires on its own");
        }

        return started;
    }
}
