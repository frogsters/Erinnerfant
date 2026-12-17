using Android;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Telecom;
using AndroidX.Core.Content;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// <see cref="IInAppCallPlacer"/> using <see cref="TelecomManager.PlaceCall"/> (issue #97). Unlike <c>ACTION_CALL</c> it starts
/// no activity of another app, so a pinned kiosk mode is not interrupted; as the default phone app Erinnerfant may also
/// place emergency calls this way.
/// </summary>
public sealed class AndroidInAppCallPlacer : IInAppCallPlacer
{
    private readonly ILogger<AndroidInAppCallPlacer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidInAppCallPlacer"/> class.
    /// </summary>
    public AndroidInAppCallPlacer(ILogger<AndroidInAppCallPlacer> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> PlaceCallAsync(string phoneNumber)
    {
        try
        {
            var context = AndroidApplication.Context;
            if (ContextCompat.CheckSelfPermission(context, Manifest.Permission.CallPhone) != Permission.Granted
                || context.GetSystemService(Context.TelecomService) is not TelecomManager telecom)
            {
                _logger.LogWarning("The call cannot be placed: no call permission or no telephony service");
                return Task.FromResult(false);
            }

            telecom.PlaceCall(AndroidUri.FromParts("tel", phoneNumber, null), new Bundle());
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Placing the call failed");
            return Task.FromResult(false);
        }
    }
}
