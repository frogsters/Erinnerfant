namespace Erinnerfant.Services.Phone;

/// <summary>
/// The calls of Erinnerfant as the default phone app (issue #97). The platform reports the calls and attaches its
/// <see cref="ICallController"/>; the call screen shows <see cref="Current"/> and acts on it. Every method never throws.
/// </summary>
public interface IOngoingCallService
{
    /// <summary>Raised, possibly on a background thread, when a call or the audio changed.</summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets the call the call screen shows: a ringing call first, then one being dialed, then the active one, then one on hold;
    /// <c>null</c> without calls.
    /// </summary>
    OngoingCall? Current { get; }

    /// <summary>Gets every reported call.</summary>
    IReadOnlyList<OngoingCall> Calls { get; }

    /// <summary>Gets the microphone and loudspeaker state.</summary>
    CallAudioStatus Audio { get; }

    /// <summary>Attaches the platform's control while it is bound, or detaches it with <c>null</c>.</summary>
    void Attach(ICallController? controller);

    /// <summary>Adds or updates a call.</summary>
    /// <param name="callId">Id of the call.</param>
    /// <param name="phoneNumber">The other side's number, or <c>null</c> if withheld.</param>
    /// <param name="contactName">The name the platform knows, or <c>null</c>; the phonebook is asked then.</param>
    /// <param name="isIncoming">Whether the other side called.</param>
    /// <param name="state">The current state.</param>
    void Report(string callId, string? phoneNumber, string? contactName, bool isIncoming, PhoneCallState state);

    /// <summary>Removes a call the platform no longer has.</summary>
    void Remove(string callId);

    /// <summary>Updates the microphone and loudspeaker state.</summary>
    void ReportAudio(CallAudioStatus audio);

    /// <summary>Answers <see cref="Current"/> if it is ringing.</summary>
    bool Answer();

    /// <summary>Rejects <see cref="Current"/> if it is ringing.</summary>
    bool Reject();

    /// <summary>Ends <see cref="Current"/>.</summary>
    bool HangUp();

    /// <summary>Takes <see cref="Current"/> off hold.</summary>
    bool Resume();

    /// <summary>Mutes or unmutes the microphone.</summary>
    bool ToggleMute();

    /// <summary>Switches between loudspeaker and earpiece.</summary>
    bool ToggleSpeaker();

    /// <summary>Sends a key tone ("0"–"9", "*", "#") on <see cref="Current"/> while it is active.</summary>
    bool SendTone(char tone);
}
