using Android;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.Content;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Emergency;

/// <summary>
/// <see cref="IEmergencyDialer"/> placing the call directly with <c>CALL_PHONE</c>, or opening the dialer with the
/// number when the permission was not granted.
/// </summary>
public sealed class AndroidEmergencyDialer : IEmergencyDialer
{
    private readonly ILogger<AndroidEmergencyDialer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidEmergencyDialer"/> class.
    /// </summary>
    public AndroidEmergencyDialer(ILogger<AndroidEmergencyDialer> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> RequestCallPermissionAsync()
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<CallPhonePermission>);
            _logger.LogInformation("Call permission: {Status}", status);
            return status == PermissionStatus.Granted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the call permission failed");
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> CallAsync(string phoneNumber)
    {
        try
        {
            var context = Platform.CurrentActivity ?? AndroidApplication.Context;
            var canCall = ContextCompat.CheckSelfPermission(context, Manifest.Permission.CallPhone) == Permission.Granted;
            var intent = new Intent(canCall ? Intent.ActionCall : Intent.ActionDial, AndroidUri.FromParts("tel", phoneNumber, null));
            if (Platform.CurrentActivity is null)
            {
                intent.AddFlags(ActivityFlags.NewTask);
            }

            await MainThread.InvokeOnMainThreadAsync(() => context.StartActivity(intent));
            _logger.LogInformation("Emergency call started ({Mode})", canCall ? "direct" : "dialer");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Starting the emergency call failed");
            return false;
        }
    }

    /// <summary>MAUI permission for placing calls, which MAUI does not provide on its own.</summary>
    private sealed class CallPhonePermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.CallPhone, true) };
    }
}
