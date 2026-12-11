using Android;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Requests <c>READ_CALL_LOG</c> and, on Android 13+, <c>POST_NOTIFICATIONS</c> through the MAUI permission API.
/// </summary>
public sealed class AndroidCallPermissionService : ICallPermissionService
{
    private readonly ICallLogReader _reader;
    private readonly ILogger<AndroidCallPermissionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallPermissionService"/> class.
    /// </summary>
    public AndroidCallPermissionService(ICallLogReader reader, ILogger<AndroidCallPermissionService> logger)
    {
        _reader = reader;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> RequestAccessAsync()
    {
        try
        {
            var callLog = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<ReadCallLogPermission>);
            _logger.LogInformation("Call log permission: {Status}", callLog);

            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                var notifications = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.PostNotifications>);
                _logger.LogInformation("Notification permission: {Status}", notifications);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the call permissions failed");
        }

        return _reader.HasAccess;
    }

    /// <summary>MAUI permission for reading the call log, which MAUI does not provide itself.</summary>
    private sealed class ReadCallLogPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.ReadCallLog, true) };
    }
}
