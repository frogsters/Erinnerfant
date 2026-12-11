using System.Runtime.Versioning;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Biometrics;
using Android.OS;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Security;
using Java.Lang;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// <see cref="IBiometricAuthService"/> using the framework <see cref="BiometricPrompt"/> (Android 9+),
/// so no additional AndroidX package is needed. Older versions report <see cref="BiometricAvailability.Unsupported"/>.
/// </summary>
public sealed class AndroidBiometricAuthService : IBiometricAuthService
{
    private readonly ILogger<AndroidBiometricAuthService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidBiometricAuthService"/> class.
    /// </summary>
    public AndroidBiometricAuthService(ILogger<AndroidBiometricAuthService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<BiometricAvailability> GetAvailabilityAsync() => Task.FromResult(GetAvailability());

    /// <inheritdoc />
    public async Task<BiometricAuthResult> AuthenticateAsync(CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(28) || GetAvailability() != BiometricAvailability.Available)
        {
            return BiometricAuthResult.Unavailable;
        }

        return await AuthenticateWithPromptAsync(cancellationToken);
    }

    [SupportedOSPlatform("android28.0")]
    private async Task<BiometricAuthResult> AuthenticateWithPromptAsync(CancellationToken cancellationToken)
    {
        var activity = Platform.CurrentActivity;
        if (activity is null)
        {
            _logger.LogWarning("Biometric prompt not shown: no current activity");
            return BiometricAuthResult.Error;
        }

        var completion = new TaskCompletionSource<BiometricAuthResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellationSignal = new CancellationSignal();
        await using var registration = cancellationToken.Register(cancellationSignal.Cancel);

        try
        {
            await MainThread.InvokeOnMainThreadAsync(() => ShowPrompt(activity, cancellationSignal, completion));
            return await completion.Task;
        }
        catch (System.Exception ex)
        {
            _logger.LogError(ex, "Biometric prompt failed");
            return BiometricAuthResult.Error;
        }
    }

    private static BiometricAvailability GetAvailability()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            return BiometricAvailability.Unsupported;
        }

        var context = AndroidApplication.Context;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            if (context.GetSystemService(Context.BiometricService) is not BiometricManager manager)
            {
                return BiometricAvailability.NoHardware;
            }

            return manager.CanAuthenticate((int)BiometricManagerAuthenticators.BiometricWeak) switch
            {
                BiometricCode.Success => BiometricAvailability.Available,
                BiometricCode.ErrorNoneEnrolled => BiometricAvailability.NotEnrolled,
                _ => BiometricAvailability.NoHardware
            };
        }

        // Android 9 and 10 offer no non-deprecated enrollment check; a missing enrollment is reported
        // by the prompt itself and handled as a fallback to the user PIN.
        var packageManager = context.PackageManager;
        var hasHardware = packageManager is not null
            && (packageManager.HasSystemFeature(PackageManager.FeatureFingerprint)
                || (OperatingSystem.IsAndroidVersionAtLeast(29)
                    && (packageManager.HasSystemFeature(PackageManager.FeatureFace)
                        || packageManager.HasSystemFeature(PackageManager.FeatureIris))));
        return hasHardware ? BiometricAvailability.Available : BiometricAvailability.NoHardware;
    }

    [SupportedOSPlatform("android28.0")]
    private static void ShowPrompt(
        global::Android.App.Activity activity,
        CancellationSignal cancellationSignal,
        TaskCompletionSource<BiometricAuthResult> completion)
    {
        var executor = activity.MainExecutor
            ?? throw new InvalidOperationException("The activity has no main executor.");

        var prompt = new BiometricPrompt.Builder(activity)
            .SetTitle(AppResources.BiometricPromptTitle)
            .SetSubtitle(AppResources.BiometricPromptSubtitle)
            .SetNegativeButton(AppResources.BiometricPromptUsePin, executor, new UsePinListener(completion))
            .Build();

        prompt.Authenticate(cancellationSignal, executor, new Callback(completion));
    }

    [SupportedOSPlatform("android28.0")]
    private sealed class Callback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<BiometricAuthResult> _completion;

        public Callback(TaskCompletionSource<BiometricAuthResult> completion)
        {
            _completion = completion;
        }

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult? result) =>
            _completion.TrySetResult(BiometricAuthResult.Succeeded);

        public override void OnAuthenticationError(BiometricErrorCode errorCode, ICharSequence? errString) =>
            _completion.TrySetResult(errorCode switch
            {
                BiometricErrorCode.UserCanceled or BiometricErrorCode.Canceled or BiometricErrorCode.Timeout => BiometricAuthResult.Canceled,
                BiometricErrorCode.Lockout or BiometricErrorCode.LockoutPermanent => BiometricAuthResult.Failed,
                BiometricErrorCode.NoBiometrics or BiometricErrorCode.HwNotPresent or BiometricErrorCode.HwUnavailable => BiometricAuthResult.Unavailable,
                _ => BiometricAuthResult.Error
            });

        // A single unrecognized attempt keeps the prompt open; only terminal errors complete.
        public override void OnAuthenticationFailed()
        {
        }
    }

    private sealed class UsePinListener : Java.Lang.Object, IDialogInterfaceOnClickListener
    {
        private readonly TaskCompletionSource<BiometricAuthResult> _completion;

        public UsePinListener(TaskCompletionSource<BiometricAuthResult> completion)
        {
            _completion = completion;
        }

        public void OnClick(IDialogInterface? dialog, int which) => _completion.TrySetResult(BiometricAuthResult.Canceled);
    }
}
