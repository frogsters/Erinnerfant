namespace Erinnerfant.ViewModels;

/// <summary>
/// Outcome of <see cref="VoiceInputViewModel.ListenAsync"/>.
/// </summary>
public enum VoiceInputStatus
{
    /// <summary>Microphone or speech recognition permission was denied.</summary>
    PermissionDenied,

    /// <summary>Text was recognized and appended.</summary>
    Recognized,

    /// <summary>Nothing was understood; the original text was restored.</summary>
    NotRecognized,

    /// <summary>The user stopped listening before anything was recognized.</summary>
    Cancelled,

    /// <summary>Speech input is switched off in the feature settings.</summary>
    Unavailable
}
