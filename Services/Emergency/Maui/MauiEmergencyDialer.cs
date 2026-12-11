using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency.Maui;

/// <summary>
/// <see cref="IEmergencyDialer"/> on MAUI <see cref="IPhoneDialer"/> for platforms other than Android; the
/// system asks once more before the call is placed.
/// </summary>
public sealed class MauiEmergencyDialer : IEmergencyDialer
{
    private readonly IPhoneDialer _phoneDialer;
    private readonly ILogger<MauiEmergencyDialer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiEmergencyDialer"/> class.
    /// </summary>
    public MauiEmergencyDialer(IPhoneDialer phoneDialer, ILogger<MauiEmergencyDialer> logger)
    {
        _phoneDialer = phoneDialer;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> RequestCallPermissionAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public async Task<bool> CallAsync(string phoneNumber)
    {
        try
        {
            if (!_phoneDialer.IsSupported)
            {
                _logger.LogWarning("Phone calls are not supported on this device");
                return false;
            }

            await MainThread.InvokeOnMainThreadAsync(() => _phoneDialer.Open(phoneNumber));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Starting the emergency call failed");
            return false;
        }
    }
}
