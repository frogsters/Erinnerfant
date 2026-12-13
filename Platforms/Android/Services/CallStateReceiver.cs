using Android.App;
using Android.Content;
using Android.Telephony;
using Erinnerfant.Services.Calls;
using CallState = Erinnerfant.Services.Calls.CallState;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Receives <c>ACTION_PHONE_STATE_CHANGED</c> (issue #69), one of Android's implicit broadcast exceptions, so it also arrives
/// while the app is closed. It needs only <c>READ_PHONE_STATE</c>; the number is not read here but comes from the call screening
/// service or the in-app dialer.
/// </summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.CallStateReceiver", Exported = false)]
[IntentFilter(new[] { TelephonyManager.ActionPhoneStateChanged })]
public sealed class CallStateReceiver : BroadcastReceiver
{
    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        var tracker = IPlatformApplication.Current?.Services.GetService<ICallTracker>();
        var state = ToState(intent?.GetStringExtra(TelephonyManager.ExtraState));
        if (tracker is null || state is null)
        {
            return;
        }

        // Keeps the process alive until the state is saved; the tracker never throws.
        var pending = GoAsync();
        _ = HandleAsync(tracker, state.Value, pending);
    }

    private static async Task HandleAsync(ICallTracker tracker, CallState state, PendingResult? pending)
    {
        try
        {
            await tracker.OnCallStateChangedAsync(state).ConfigureAwait(false);
        }
        finally
        {
            pending?.Finish();
        }
    }

    private static CallState? ToState(string? extra)
    {
        if (extra == TelephonyManager.ExtraStateRinging)
        {
            return CallState.Ringing;
        }

        if (extra == TelephonyManager.ExtraStateOffhook)
        {
            return CallState.OffHook;
        }

        return extra == TelephonyManager.ExtraStateIdle ? CallState.Idle : null;
    }
}
