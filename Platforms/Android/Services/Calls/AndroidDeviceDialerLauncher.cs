using Android.Content;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Calls;

/// <summary>
/// <see cref="IDeviceDialerLauncher"/> starting <c>ACTION_DIAL</c> without a number, which opens the default phone app
/// and needs no permission.
/// </summary>
public sealed class AndroidDeviceDialerLauncher : IDeviceDialerLauncher
{
    private readonly ILogger<AndroidDeviceDialerLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceDialerLauncher"/> class.
    /// </summary>
    public AndroidDeviceDialerLauncher(ILogger<AndroidDeviceDialerLauncher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> OpenDialerAsync()
    {
        try
        {
            var intent = new Intent(Intent.ActionDial);
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var activity = Platform.CurrentActivity;
                if (activity is null)
                {
                    intent.AddFlags(ActivityFlags.NewTask);
                }

                (activity ?? AndroidApplication.Context).StartActivity(intent);
            });
            _logger.LogInformation("Opened the phone app");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the phone app failed");
            return false;
        }
    }
}
