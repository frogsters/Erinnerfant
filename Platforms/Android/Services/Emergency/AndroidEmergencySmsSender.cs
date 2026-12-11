using Android;
using Android.Content.PM;
using Android.Telephony;
using AndroidX.Core.Content;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Emergency;

/// <summary>
/// <see cref="IEmergencySmsSender"/> sending directly with <see cref="SmsManager"/> and <c>SEND_SMS</c> (issue #33), so the
/// message goes out without any confirmation on the screen.
/// </summary>
public sealed class AndroidEmergencySmsSender : IEmergencySmsSender
{
    private readonly ILogger<AndroidEmergencySmsSender> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidEmergencySmsSender"/> class.
    /// </summary>
    public AndroidEmergencySmsSender(ILogger<AndroidEmergencySmsSender> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported =>
        AndroidApplication.Context.PackageManager?.HasSystemFeature(PackageManager.FeatureTelephony) == true;

    /// <inheritdoc />
    public bool HasPermission =>
        ContextCompat.CheckSelfPermission(AndroidApplication.Context, Manifest.Permission.SendSms) == Permission.Granted;

    /// <inheritdoc />
    public async Task<bool> RequestPermissionAsync()
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<SendSmsPermission>);
            _logger.LogInformation("Text message permission: {Status}", status);
            return status == PermissionStatus.Granted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the text message permission failed");
            return false;
        }
    }

    /// <inheritdoc />
    public Task<bool> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasPermission)
        {
            return Task.FromResult(false);
        }

        var manager = GetManager();
        if (manager is null)
        {
            _logger.LogWarning("The text message service is unavailable");
            return Task.FromResult(false);
        }

        // The map link may push the text over one message, so it is sent in parts.
        var parts = manager.DivideMessage(text);
        if (parts is null || parts.Count <= 1)
        {
            manager.SendTextMessage(phoneNumber, null, text, null, null);
        }
        else
        {
            manager.SendMultipartTextMessage(phoneNumber, null, parts, null, null);
        }

        _logger.LogInformation("Location text message handed to the system");
        return Task.FromResult(true);
    }

    private static SmsManager? GetManager() => OperatingSystem.IsAndroidVersionAtLeast(31)
        ? (SmsManager?)AndroidApplication.Context.GetSystemService(Java.Lang.Class.FromType(typeof(SmsManager)))
        : SmsManager.Default;

    /// <summary>MAUI permission for sending text messages, which MAUI does not provide on its own.</summary>
    private sealed class SendSmsPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.SendSms, true) };
    }
}
