using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Phone;

/// <summary>
/// <see cref="IPhoneCallLauncher"/> keeping calls inside Erinnerfant while it is the default phone app (issue #97): the call
/// is placed through the telephony service and shows in the own call screen, so a pinned kiosk mode stays pinned. Otherwise,
/// or if that fails, the call goes through the <see cref="IEmergencyDialer"/> as before, which starts the device's phone app.
/// </summary>
public sealed class InAppPreferringCallLauncher : IPhoneCallLauncher
{
    private readonly IDefaultDialerService _dialerRole;
    private readonly IInAppCallPlacer _placer;
    private readonly IEmergencyDialer _fallback;
    private readonly ILogger<InAppPreferringCallLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="InAppPreferringCallLauncher"/> class.
    /// </summary>
    public InAppPreferringCallLauncher(
        IDefaultDialerService dialerRole,
        IInAppCallPlacer placer,
        IEmergencyDialer fallback,
        ILogger<InAppPreferringCallLauncher> logger)
    {
        _dialerRole = dialerRole;
        _placer = placer;
        _fallback = fallback;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> CallAsync(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return false;
        }

        try
        {
            if (_dialerRole.IsDefaultDialer)
            {
                if (await _fallback.RequestCallPermissionAsync() && await _placer.PlaceCallAsync(phoneNumber))
                {
                    _logger.LogInformation("Call placed in the own call screen");
                    return true;
                }

                _logger.LogWarning("Placing the call in the own call screen failed; using the phone app instead");
            }

            return await _fallback.CallAsync(phoneNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Starting the call failed");
            return false;
        }
    }
}
