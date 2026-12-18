using Android.App;
using Android.App.Roles;
using Android.Content;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidSettings = Android.Provider.Settings;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// <see cref="IDefaultDialerService"/> over <see cref="RoleManager"/> (issue #97). <see cref="MainActivity"/> forwards the role
/// dialog's result.
/// </summary>
public sealed class AndroidDefaultDialerService : IDefaultDialerService
{
    /// <summary>Request code of the role dialog in <c>MainActivity.OnActivityResult</c>.</summary>
    public const int RoleRequestCode = 46_902;

    private readonly IKioskService _kiosk;
    private readonly ILogger<AndroidDefaultDialerService> _logger;
    private TaskCompletionSource<bool>? _pendingRole;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDefaultDialerService"/> class.
    /// </summary>
    public AndroidDefaultDialerService(IKioskService kiosk, ILogger<AndroidDefaultDialerService> logger)
    {
        _kiosk = kiosk;
        _logger = logger;
    }

    private static RoleManager? Roles => AndroidApplication.Context.GetSystemService(Context.RoleService) as RoleManager;

    /// <inheritdoc />
    public bool IsSupported
    {
        get
        {
            try
            {
                return Roles?.IsRoleAvailable(RoleManager.RoleDialer) == true;
            }
            catch (Java.Lang.Exception ex)
            {
                _logger.LogWarning(ex, "Reading the default phone app role failed");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public bool IsDefaultDialer
    {
        get
        {
            try
            {
                return Roles is { } roles && roles.IsRoleAvailable(RoleManager.RoleDialer) && roles.IsRoleHeld(RoleManager.RoleDialer);
            }
            catch (Java.Lang.Exception ex)
            {
                _logger.LogWarning(ex, "Reading the default phone app role failed");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> RequestDefaultDialerAsync()
    {
        if (IsDefaultDialer)
        {
            return true;
        }

        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is null || Roles is not { } roles || !roles.IsRoleAvailable(RoleManager.RoleDialer))
            {
                _logger.LogWarning("The default phone app role cannot be requested on this device");
                return false;
            }

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Interlocked.Exchange(ref _pendingRole, completion)?.TrySetResult(false);
            var intent = roles.CreateRequestRoleIntent(RoleManager.RoleDialer);
            ExternalSystemUi.Begin();
            await MainThread.InvokeOnMainThreadAsync(() => activity.StartActivityForResult(intent, RoleRequestCode));
            await completion.Task;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the default phone app role failed");
        }

        var held = IsDefaultDialer;
        _logger.LogInformation("Default phone app role held: {Held}", held);
        return held;
    }

    /// <inheritdoc />
    public async Task<bool> OpenDefaultAppsSettingsAsync()
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var intent = new Intent(AndroidSettings.ActionManageDefaultAppsSettings);
                var activity = Platform.CurrentActivity;
                if (activity is null)
                {
                    intent.AddFlags(ActivityFlags.NewTask);
                }

                _kiosk.PrepareForExternalApp();
                ExternalSystemUi.Begin();
                (activity ?? AndroidApplication.Context).StartActivity(intent);
            });
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the default apps settings failed");
            return false;
        }
    }

    /// <summary>Completes a pending role request; called by <see cref="MainActivity"/> for <see cref="RoleRequestCode"/>.</summary>
    public void OnRoleRequestResult(Result resultCode) =>
        Interlocked.Exchange(ref _pendingRole, null)?.TrySetResult(resultCode == Result.Ok);
}
