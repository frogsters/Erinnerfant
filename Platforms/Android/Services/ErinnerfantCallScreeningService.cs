using Android.App;
using Android.Telecom;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidCall = Android.Telecom.Call;
using CallDirection = Erinnerfant.Models.CallDirection;
using TelecomCallDirection = Android.Telecom.CallDirection;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Call screening service of the <c>ROLE_CALL_SCREENING</c> role (issue #69): Android 11+ reports every incoming and outgoing
/// call with its number and direction, without <c>READ_CALL_LOG</c>. Erinnerfant never blocks, silences or rejects a call: it
/// allows every call at once, well within Android's five-second limit, and only then hands the call to the
/// <see cref="ICallTracker"/>.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.CallScreeningService",
    Permission = "android.permission.BIND_SCREENING_SERVICE",
    Exported = true)]
[IntentFilter(new[] { "android.telecom.CallScreeningService" })]
public sealed class ErinnerfantCallScreeningService : CallScreeningService
{
    /// <inheritdoc />
    public override void OnScreenCall(AndroidCall.Details callDetails)
    {
        var services = IPlatformApplication.Current?.Services;
        var logger = services?.GetService<ILogger<ErinnerfantCallScreeningService>>();
        try
        {
            RespondToCall(callDetails, new CallResponse.Builder().Build()!);
        }
        catch (Java.Lang.Exception ex)
        {
            logger?.LogError(ex, "Allowing the screened call failed");
        }

        var tracker = services?.GetService<ICallTracker>();
        if (tracker is null)
        {
            return;
        }

        var number = callDetails.GetHandle()?.SchemeSpecificPart;
        var direction = OperatingSystem.IsAndroidVersionAtLeast(29)
            && callDetails.CallDirection == TelecomCallDirection.Outgoing
            ? CallDirection.Outgoing
            : CallDirection.Incoming;

        // Never throws; the service must return at once.
        _ = tracker.OnCallScreenedAsync(number, direction);
    }
}
