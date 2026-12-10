namespace Erinnerfant.Services.Speech;

/// <summary>
/// Outcome of a speech recognition attempt.
/// </summary>
/// <param name="IsSuccessful">Whether recognition completed without error.</param>
/// <param name="Text">Recognized text; empty if nothing was understood.</param>
public sealed record SpeechRecognitionResult(bool IsSuccessful, string Text)
{
    /// <summary>A failed recognition without text.</summary>
    public static SpeechRecognitionResult Failed { get; } = new(false, string.Empty);
}
