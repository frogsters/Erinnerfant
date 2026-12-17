using Android.App;
using Android.OS;
using Android.Telecom;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidCall = Android.Telecom.Call;
using TelecomCallState = Android.Telecom.CallState;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// In-call service of the default phone app (<c>ROLE_DIALER</c>, issue #97). Android binds it for every call while Erinnerfant
/// holds the role; it reports the calls to the <see cref="IOngoingCallService"/> and carries out what the call screen asks
/// for. Telecom still plays the ringtone itself, because the service does not declare <c>IN_CALL_SERVICE_RINGING</c>.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.InCallService",
    Permission = "android.permission.BIND_INCALL_SERVICE",
    Exported = true)]
[IntentFilter(new[] { "android.telecom.InCallService" })]
[MetaData("android.telecom.IN_CALL_SERVICE_UI", Value = "true")]
public sealed class ErinnerfantInCallService : InCallService, ICallController
{
    private static readonly TimeSpan ToneLength = TimeSpan.FromMilliseconds(250);

    private readonly Dictionary<string, (AndroidCall Call, CallCallback Callback)> _calls = new(StringComparer.Ordinal);
    private readonly Handler _handler = new(Looper.MainLooper!);
    private IOngoingCallService? _ongoing;
    private ILogger? _logger;
    private int _nextId;

    /// <inheritdoc />
    public override void OnCreate()
    {
        base.OnCreate();
        var services = IPlatformApplication.Current?.Services;
        _logger = services?.GetService<ILogger<ErinnerfantInCallService>>();
        _ongoing = services?.GetService<IOngoingCallService>();
        _ongoing?.Attach(this);
        services?.GetService<AndroidInCallPresenter>()?.Start();
        _logger?.LogInformation("In-call service bound");
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _handler.RemoveCallbacksAndMessages(null);
        foreach (var (call, callback) in _calls.Values)
        {
            call.UnregisterCallback(callback);
        }

        _calls.Clear();
        _ongoing?.Attach(null);
        _logger?.LogInformation("In-call service unbound");
        base.OnDestroy();
    }

    /// <inheritdoc />
    public override void OnCallAdded(AndroidCall? call)
    {
        base.OnCallAdded(call);
        if (call is null)
        {
            return;
        }

        var id = (++_nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var callback = new CallCallback(this);
        _calls[id] = (call, callback);
        call.RegisterCallback(callback);
        Report(call);
    }

    /// <inheritdoc />
    public override void OnCallRemoved(AndroidCall? call)
    {
        base.OnCallRemoved(call);
        if (FindId(call) is not { } id)
        {
            return;
        }

        var (androidCall, callback) = _calls[id];
        androidCall.UnregisterCallback(callback);
        _calls.Remove(id);
        _ongoing?.Remove(id);
    }

#pragma warning disable CA1422 // Replaced on Android 14 by call endpoints, but still reported there.
    /// <inheritdoc />
    public override void OnCallAudioStateChanged(CallAudioState? audioState)
    {
        base.OnCallAudioStateChanged(audioState);
        if (audioState is null)
        {
            return;
        }

        _ongoing?.ReportAudio(new CallAudioStatus(audioState.IsMuted, audioState.Route == CallAudioRoute.Speaker));
    }

    /// <inheritdoc />
    public bool SetSpeaker(bool speakerOn) => Run("switch the speaker", () => SetAudioRoute(speakerOn ? CallAudioRoute.Speaker : CallAudioRoute.WiredOrEarpiece));
#pragma warning restore CA1422

    /// <inheritdoc />
    bool ICallController.SetMuted(bool muted) => Run("mute", () => SetMuted(muted));

    /// <inheritdoc />
    public bool Answer(string callId) => RunOnCall(callId, "answer", call => call.Answer((int)VideoProfileState.AudioOnly));

    /// <inheritdoc />
    public bool Reject(string callId) => RunOnCall(callId, "reject", call => call.Reject(false, null));

    /// <inheritdoc />
    public bool HangUp(string callId) => RunOnCall(callId, "hang up", call => call.Disconnect());

    /// <inheritdoc />
    public bool Resume(string callId) => RunOnCall(callId, "resume", call => call.Unhold());

    /// <inheritdoc />
    public bool PlayDtmf(string callId, char tone) => RunOnCall(callId, "send a key tone", call =>
    {
        call.PlayDtmfTone(tone);
        _handler.PostDelayed(() => Run("stop the key tone", call.StopDtmfTone), (long)ToneLength.TotalMilliseconds);
    });

    /// <summary>Maps Android's call state to the state of the call screen.</summary>
    internal static PhoneCallState MapState(TelecomCallState state) => state switch
    {
        TelecomCallState.Ringing or TelecomCallState.SimulatedRinging => PhoneCallState.Ringing,
        TelecomCallState.New or TelecomCallState.Dialing or TelecomCallState.SelectPhoneAccount => PhoneCallState.Dialing,
        TelecomCallState.Connecting or TelecomCallState.PullingCall => PhoneCallState.Connecting,
        TelecomCallState.Active or TelecomCallState.AudioProcessing => PhoneCallState.Active,
        TelecomCallState.Holding => PhoneCallState.Holding,
        TelecomCallState.Disconnecting => PhoneCallState.Disconnecting,
        _ => PhoneCallState.Disconnected
    };

    private static TelecomCallState ReadState(AndroidCall call)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && call.GetDetails() is { } details)
        {
            return (TelecomCallState)details.State;
        }

#pragma warning disable CA1422 // Call.State is the only source before Android 12.
        return (TelecomCallState)call.State;
#pragma warning restore CA1422
    }

    private void Report(AndroidCall call)
    {
        if (FindId(call) is not { } id || _ongoing is null)
        {
            return;
        }

        try
        {
            var details = call.GetDetails();
            var state = MapState(ReadState(call));
            var isIncoming = details?.CallDirection == CallDirection.Incoming || state == PhoneCallState.Ringing;
            _ongoing.Report(id, details?.GetHandle()?.SchemeSpecificPart, details?.ContactDisplayName, isIncoming, state);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Reporting call {CallId} failed", id);
        }
    }

    private string? FindId(AndroidCall? call)
    {
        if (call is null)
        {
            return null;
        }

        foreach (var (id, entry) in _calls)
        {
            if (entry.Call.Equals(call))
            {
                return id;
            }
        }

        return null;
    }

    private bool RunOnCall(string callId, string action, Action<AndroidCall> command) =>
        _calls.TryGetValue(callId, out var entry) && Run(action, () => command(entry.Call));

    private bool Run(string action, Action command)
    {
        try
        {
            command();
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Trying to {Action} failed", action);
            return false;
        }
    }

    private sealed class CallCallback : AndroidCall.Callback
    {
        private readonly ErinnerfantInCallService _service;

        public CallCallback(ErinnerfantInCallService service)
        {
            _service = service;
        }

        public override void OnStateChanged(AndroidCall? call, TelecomCallState state)
        {
            if (call is not null)
            {
                _service.Report(call);
            }
        }

        public override void OnDetailsChanged(AndroidCall? call, AndroidCall.Details? details)
        {
            if (call is not null)
            {
                _service.Report(call);
            }
        }
    }
}
