using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Telephony;
using AndroidX.Core.Content;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Emergency;

/// <summary>
/// <see cref="IEmergencySmsSender"/> sending directly with <see cref="SmsManager"/> and <c>SEND_SMS</c> (issues #33 and #51),
/// so the message goes out without any confirmation on the screen. The number is normalized first, the message goes
/// through the default SMS SIM, and the sent confirmation of the mobile network is awaited and reported.
/// </summary>
public sealed class AndroidEmergencySmsSender : IEmergencySmsSender
{
    /// <summary>Longest wait for the sent confirmation when the caller does not cancel earlier.</summary>
    private static readonly TimeSpan ConfirmationTimeout = TimeSpan.FromSeconds(30);

    private const string SentActionPrefix = "at.erinnerfant.action.EMERGENCY_SMS_SENT.";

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
            ExternalSystemUi.Begin();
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
    public async Task<EmergencySmsSendResult> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (!EmergencyPhoneNumber.TryNormalize(phoneNumber, out var number))
        {
            _logger.LogWarning("Location text message not sent: the phone number is not dialable");
            return new EmergencySmsSendResult(EmergencySmsSendStatus.InvalidNumber);
        }

        if (!IsSupported)
        {
            return new EmergencySmsSendResult(EmergencySmsSendStatus.Unsupported);
        }

        if (!HasPermission)
        {
            _logger.LogWarning("Location text message not sent: the permission to send text messages is missing");
            return new EmergencySmsSendResult(EmergencySmsSendStatus.PermissionMissing);
        }

        var manager = GetManager();
        if (manager is null)
        {
            _logger.LogWarning("Location text message not sent: the text message service is unavailable");
            return new EmergencySmsSendResult(EmergencySmsSendStatus.Failed);
        }

        var context = AndroidApplication.Context;
        SentReceiver? receiver = null;
        try
        {
            // The map link may push the text over one message, so it is sent in parts when needed.
            var parts = manager.DivideMessage(text);
            var partCount = Math.Max(1, parts?.Count ?? 0);
            var action = SentActionPrefix + Guid.NewGuid().ToString("N");
            receiver = new SentReceiver(partCount);
            ContextCompat.RegisterReceiver(context, receiver, new IntentFilter(action), ContextCompat.ReceiverNotExported);
            var sentIntents = Enumerable.Range(0, partCount).Select(part => CreateSentIntent(context, action, part)).ToList();

            if (parts is null || partCount == 1)
            {
                manager.SendTextMessage(number, null, text, sentIntents[0], null);
            }
            else
            {
                manager.SendMultipartTextMessage(number, null, parts, sentIntents, null);
            }

            _logger.LogInformation("Location text message handed to the system in {Parts} part(s)", partCount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Location text message could not be handed to the system");
            Unregister(context, receiver);
            return new EmergencySmsSendResult(EmergencySmsSendStatus.Failed);
        }

        try
        {
            return await WaitForConfirmationAsync(receiver, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Unregister(context, receiver);
        }
    }

    private async Task<EmergencySmsSendResult> WaitForConfirmationAsync(SentReceiver receiver, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConfirmationTimeout);
        await using (timeout.Token.Register(() => receiver.Completion.TrySetResult(null)))
        {
            var result = await receiver.Completion.Task.ConfigureAwait(false);
            if (result is null)
            {
                _logger.LogInformation("Location text message not confirmed by the mobile network yet");
                return new EmergencySmsSendResult(EmergencySmsSendStatus.HandedToSystem);
            }

            _logger.Log(
                result.Status == EmergencySmsSendStatus.Sent ? LogLevel.Information : LogLevel.Warning,
                "Location text message confirmation: {Status} (error code {ErrorCode})",
                result.Status,
                result.ErrorCode);
            return result;
        }
    }

    /// <summary>
    /// Gets the <see cref="SmsManager"/> of the default SMS SIM. On dual-SIM phones such as the Galaxy S22 Ultra the
    /// plain system manager may have no subscription, so the default SMS subscription is chosen explicitly when known.
    /// </summary>
    private SmsManager? GetManager()
    {
        try
        {
            var subscriptionId = SmsManager.DefaultSmsSubscriptionId;
            var hasSubscription = subscriptionId != SubscriptionManager.InvalidSubscriptionId;
            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                var system = AndroidApplication.Context.GetSystemService(Java.Lang.Class.FromType(typeof(SmsManager))) as SmsManager;
                if (system is not null && hasSubscription)
                {
                    return system.CreateForSubscriptionId(subscriptionId);
                }

                return system;
            }

            return hasSubscription ? SmsManager.GetSmsManagerForSubscriptionId(subscriptionId) : SmsManager.Default;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Getting the text message service failed");
            return null;
        }
    }

    private static PendingIntent CreateSentIntent(Context context, string action, int part)
    {
        var intent = new Intent(action).SetPackage(context.PackageName);
        return PendingIntent.GetBroadcast(context, part, intent, PendingIntentFlags.Immutable | PendingIntentFlags.OneShot)
            ?? throw new InvalidOperationException("The sent confirmation could not be created.");
    }

    private void Unregister(Context context, SentReceiver? receiver)
    {
        if (receiver is null)
        {
            return;
        }

        try
        {
            context.UnregisterReceiver(receiver);
        }
        catch (Java.Lang.IllegalArgumentException ex)
        {
            _logger.LogDebug(ex, "The sent confirmation receiver was not registered");
        }

        receiver.Dispose();
    }

    /// <summary>Completes with <see cref="EmergencySmsSendStatus.Sent"/> once every part was confirmed, or with the first error.</summary>
    private sealed class SentReceiver : BroadcastReceiver
    {
        private int _remainingParts;

        public SentReceiver(int partCount)
        {
            _remainingParts = partCount;
        }

        public TaskCompletionSource<EmergencySmsSendResult?> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override void OnReceive(Context? context, Intent? intent)
        {
            var code = (int)ResultCode;
            if (code != (int)global::Android.App.Result.Ok)
            {
                Completion.TrySetResult(EmergencySmsSendResult.FromNetworkError(code));
                return;
            }

            if (Interlocked.Decrement(ref _remainingParts) <= 0)
            {
                Completion.TrySetResult(new EmergencySmsSendResult(EmergencySmsSendStatus.Sent));
            }
        }
    }

    /// <summary>MAUI permission for sending text messages, which MAUI does not provide on its own.</summary>
    private sealed class SendSmsPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            new[] { (Manifest.Permission.SendSms, true) };
    }
}
