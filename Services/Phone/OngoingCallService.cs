using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Phone;

/// <summary>
/// Default <see cref="IOngoingCallService"/>. Each new call is also reported to the <see cref="ICallTracker"/> with its number
/// and direction, so the diary records calls in the own call screen even without the call screening role (issue #69); the
/// tracker merges this with a report of the screening service, so a call is never recorded twice.
/// </summary>
public sealed class OngoingCallService : IOngoingCallService
{
    private readonly object _gate = new();
    private readonly Dictionary<string, OngoingCall> _calls = new(StringComparer.Ordinal);
    private readonly IPhonebookService _phonebook;
    private readonly ICallTracker _tracker;
    private readonly TimeProvider _time;
    private readonly ILogger<OngoingCallService> _logger;
    private ICallController? _controller;
    private CallAudioStatus _audio = CallAudioStatus.Default;

    /// <summary>
    /// Initializes a new instance of the <see cref="OngoingCallService"/> class.
    /// </summary>
    public OngoingCallService(IPhonebookService phonebook, ICallTracker tracker, TimeProvider time, ILogger<OngoingCallService> logger)
    {
        _phonebook = phonebook;
        _tracker = tracker;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public OngoingCall? Current
    {
        get
        {
            lock (_gate)
            {
                return SelectCurrent(_calls.Values);
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<OngoingCall> Calls
    {
        get
        {
            lock (_gate)
            {
                return _calls.Values.OrderBy(c => c.AddedAtUtc).ToList().AsReadOnly();
            }
        }
    }

    /// <inheritdoc />
    public CallAudioStatus Audio
    {
        get
        {
            lock (_gate)
            {
                return _audio;
            }
        }
    }

    /// <summary>Picks the call to show; see <see cref="IOngoingCallService.Current"/>.</summary>
    public static OngoingCall? SelectCurrent(IEnumerable<OngoingCall> calls) =>
        calls.OrderBy(c => Priority(c.State)).ThenByDescending(c => c.AddedAtUtc).FirstOrDefault();

    /// <inheritdoc />
    public void Attach(ICallController? controller)
    {
        lock (_gate)
        {
            _controller = controller;
            if (controller is null)
            {
                // Without the platform's binding no call can go on.
                _calls.Clear();
                _audio = CallAudioStatus.Default;
            }
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public void Report(string callId, string? phoneNumber, string? contactName, bool isIncoming, PhoneCallState state)
    {
        if (string.IsNullOrEmpty(callId))
        {
            return;
        }

        var number = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        var isNew = false;
        try
        {
            var contact = _phonebook.FindByNumber(number);
            var name = string.IsNullOrWhiteSpace(contactName) ? contact?.DisplayName : contactName.Trim();
            var photoUri = contact?.PhotoUri;
            var now = _time.GetUtcNow().UtcDateTime;
            lock (_gate)
            {
                isNew = !_calls.TryGetValue(callId, out var before);
                var connectedAt = before?.ConnectedAtUtc ?? (state == PhoneCallState.Active ? now : null);
                _calls[callId] = new OngoingCall(
                    callId,
                    number ?? before?.PhoneNumber,
                    name ?? before?.ContactName,
                    isIncoming,
                    state,
                    before?.AddedAtUtc ?? now,
                    connectedAt,
                    photoUri ?? before?.PhotoUri);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating call {CallId} failed", callId);
            return;
        }

        if (isNew)
        {
            _logger.LogInformation("Call {Direction} in the own call screen", isIncoming ? "incoming" : "outgoing");
            if (number is not null)
            {
                // Never throws.
                _ = _tracker.OnCallScreenedAsync(number, isIncoming ? CallDirection.Incoming : CallDirection.Outgoing);
            }
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public void Remove(string callId)
    {
        bool removed;
        lock (_gate)
        {
            removed = _calls.Remove(callId);
            if (_calls.Count == 0)
            {
                _audio = CallAudioStatus.Default;
            }
        }

        if (removed)
        {
            RaiseChanged();
        }
    }

    /// <inheritdoc />
    public void ReportAudio(CallAudioStatus audio)
    {
        ArgumentNullException.ThrowIfNull(audio);
        lock (_gate)
        {
            if (_audio == audio)
            {
                return;
            }

            _audio = audio;
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public bool Answer() => Act("answer", c => c.State == PhoneCallState.Ringing, (controller, call) => controller.Answer(call.Id));

    /// <inheritdoc />
    public bool Reject() => Act("reject", c => c.State == PhoneCallState.Ringing, (controller, call) => controller.Reject(call.Id));

    /// <inheritdoc />
    public bool HangUp() => Act("hang up", c => !c.IsEnding, (controller, call) => controller.HangUp(call.Id));

    /// <inheritdoc />
    public bool Resume() => Act("resume", c => c.State == PhoneCallState.Holding, (controller, call) => controller.Resume(call.Id));

    /// <inheritdoc />
    public bool ToggleMute()
    {
        var muted = !Audio.IsMuted;
        return Act("mute", IsTalking, (controller, _) => controller.SetMuted(muted));
    }

    /// <inheritdoc />
    public bool ToggleSpeaker()
    {
        var speaker = !Audio.IsSpeakerOn;
        return Act("switch the speaker", IsTalking, (controller, _) => controller.SetSpeaker(speaker));
    }

    /// <inheritdoc />
    public bool SendTone(char tone)
    {
        if (!char.IsAsciiDigit(tone) && tone is not ('*' or '#'))
        {
            return false;
        }

        return Act("send a key tone", c => c.State == PhoneCallState.Active, (controller, call) => controller.PlayDtmf(call.Id, tone));
    }

    private static bool IsTalking(OngoingCall call) =>
        call.State is PhoneCallState.Dialing or PhoneCallState.Connecting or PhoneCallState.Active or PhoneCallState.Holding;

    private static int Priority(PhoneCallState state) => state switch
    {
        PhoneCallState.Ringing => 0,
        PhoneCallState.Dialing or PhoneCallState.Connecting => 1,
        PhoneCallState.Active => 2,
        PhoneCallState.Holding => 3,
        PhoneCallState.Disconnecting => 4,
        _ => 5
    };

    private bool Act(string action, Func<OngoingCall, bool> isPossible, Func<ICallController, OngoingCall, bool> command)
    {
        ICallController? controller;
        OngoingCall? call;
        lock (_gate)
        {
            controller = _controller;
            call = SelectCurrent(_calls.Values);
        }

        if (controller is null || call is null || !isPossible(call))
        {
            _logger.LogDebug("Cannot {Action}: no suitable call", action);
            return false;
        }

        try
        {
            var done = command(controller, call);
            if (!done)
            {
                _logger.LogWarning("The platform refused to {Action}", action);
            }

            return done;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Trying to {Action} failed", action);
            return false;
        }
    }

    private void RaiseChanged()
    {
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            // The platform's call callbacks must never fail because of a subscriber.
            _logger.LogError(ex, "A subscriber to the call changes failed");
        }
    }
}
