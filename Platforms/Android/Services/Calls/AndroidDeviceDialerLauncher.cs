using Android.Content;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Calls;

/// <summary>
/// <see cref="IDeviceDialerLauncher"/> starting <c>ACTION_DIAL</c> without a number, which opens the default phone app, or
/// <c>ACTION_VIEW</c> of the call list type, which opens its recent calls; neither needs a permission.
/// </summary>
public sealed class AndroidDeviceDialerLauncher : IDeviceDialerLauncher
{
    // The type of the call list the phone app shows; the call log itself is never read (issue #69).
    private const string CallListMimeType = "vnd.android.cursor.dir/calls";

    private readonly ILogger<AndroidDeviceDialerLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceDialerLauncher"/> class.
    /// </summary>
    public AndroidDeviceDialerLauncher(ILogger<AndroidDeviceDialerLauncher> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> OpenDialerAsync() => StartAsync(new Intent(Intent.ActionDial), "the phone app");

    /// <inheritdoc />
    public Task<bool> OpenCallHistoryAsync()
    {
        var intent = new Intent(Intent.ActionView).SetType(CallListMimeType);
        if (intent.ResolveActivity(AndroidApplication.Context.PackageManager!) is null)
        {
            // A phone app without its own call list screen still shows its recent calls next to the keypad.
            intent = new Intent(Intent.ActionDial);
        }

        return StartAsync(intent, "the call list");
    }

    private async Task<bool> StartAsync(Intent intent, string target)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var activity = Platform.CurrentActivity;
                if (activity is null)
                {
                    intent.AddFlags(ActivityFlags.NewTask);
                }

                (activity ?? AndroidApplication.Context).StartActivity(intent);
            });
            _logger.LogInformation("Opened {Target}", target);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening {Target} failed", target);
            return false;
        }
    }
}
