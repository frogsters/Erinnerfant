namespace Erinnerfant.Services.Phone;

/// <summary>
/// The platform's control of the calls of the default phone app (issue #97), e.g. Android's in-call service. Every method
/// never throws and returns <c>false</c> if the call is gone or the platform refused.
/// </summary>
public interface ICallController
{
    /// <summary>Answers a ringing call.</summary>
    bool Answer(string callId);

    /// <summary>Rejects a ringing call.</summary>
    bool Reject(string callId);

    /// <summary>Ends a call.</summary>
    bool HangUp(string callId);

    /// <summary>Takes a call off hold.</summary>
    bool Resume(string callId);

    /// <summary>Mutes or unmutes the microphone.</summary>
    bool SetMuted(bool muted);

    /// <summary>Switches between loudspeaker and earpiece.</summary>
    bool SetSpeaker(bool speakerOn);

    /// <summary>Sends a key tone, e.g. for a phone menu.</summary>
    bool PlayDtmf(string callId, char tone);
}
