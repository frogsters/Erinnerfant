using Android;
using Android.App;
using Android.App.Roles;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.Content;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// <see cref="ICallDetectionAccess"/> on Android (issue #69): <c>READ_PHONE_STATE</c> through the MAUI permission API and the
/// call screening role through <see cref="RoleManager"/>. <see cref="MainActivity"/> forwards the role dialog's result.
/// </summary>
public sealed class AndroidCallDetectionAccess : ICallDetectionAccess
{
    /// <summary>Request code of the role dialog in <c>MainActivity.OnActivityResult</c>.</summary>
    public const int RoleRequestCode = 46_901;

    private readonly ILogger<AndroidCallDetectionAccess> _logger;
    private TaskCompletionSource<bool>? _pendingRole;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallDetectionAccess"/> class.
    /// </summary>
    public AndroidCallDetectionAccess(ILogger<AndroidCallDetectionAccess> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(29);

    /// <inheritdoc />
    public bool CanTrackCallState =>
        ContextCompat.CheckSelfPermission(AppContext, Manifest.Permission.ReadPhoneState) == Permission.Granted;

    /// <inheritdoc />
    public bool IsCallScreeningRoleHeld
    {
        get
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                return false;
            }

            try
            {
                return AppContext.GetSystemService(Context.RoleService) is RoleManager roles
                    && roles.IsRoleAvailable(RoleManager.RoleCallScreening)
                    && roles.IsRoleHeld(RoleManager.RoleCallScreening);
            }
            catch (Java.Lang.Exception ex)
            {
                _logger.LogWarning(ex, "Reading the call screening role failed");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> RequestCallStateAccessAsync()
    {
        try
        {
            ExternalSystemUi.Begin();
            var phoneState = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<ReadPhoneStatePermission>);
            _logger.LogInformation("Phone state permission: {Status}", phoneState);

            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                ExternalSystemUi.Begin();
                var notifications = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.PostNotifications>);
                _logger.LogInformation("Notification permission: {Status}", notifications);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the call permissions failed");
        }

        return CanTrackCallState;
    }

    /// <inheritdoc />
    public async Task<bool> RequestCallScreeningRoleAsync()
    {
        if (IsCallScreeningRoleHeld || !OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            return IsCallScreeningRoleHeld;
        }

        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is null || AppContext.GetSystemService(Context.RoleService) is not RoleManager roles
                || !roles.IsRoleAvailable(RoleManager.RoleCallScreening))
            {
                _logger.LogWarning("The call screening role cannot be requested on this device");
                return false;
            }

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Interlocked.Exchange(ref _pendingRole, completion)?.TrySetResult(false);
            var intent = roles.CreateRequestRoleIntent(RoleManager.RoleCallScreening);
            ExternalSystemUi.Begin();
            await MainThread.InvokeOnMainThreadAsync(() => activity.StartActivityForResult(intent, RoleRequestCode));
            await completion.Task;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the call screening role failed");
        }

        var held = IsCallScreeningRoleHeld;
        _logger.LogInformation("Call screening role held: {Held}", held);
        return held;
    }

    /// <summary>Completes a pending role request; called by <see cref="MainActivity"/> for <see cref="RoleRequestCode"/>.</summary>
    public void OnRoleRequestResult(Result resultCode) =>
        Interlocked.Exchange(ref _pendingRole, null)?.TrySetResult(resultCode == Result.Ok);

    /// <summary>MAUI permission for reading the phone state, requested without <c>READ_CALL_LOG</c>.</summary>
    private sealed class ReadPhoneStatePermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.ReadPhoneState, true) };
    }
}
