namespace Erinnerfant.Services.Ai;

/// <summary>
/// Silent AI helpers of the <c>AiHelper</c> feature package: recall questions, simpler texts, cleaned-up
/// speech input and text recognition on photos.
/// </summary>
/// <remarks>
/// <para>
/// Every request goes through <see cref="IAiBackendClient"/> to the Erinnerfant backend (ASP.NET Core),
/// which alone talks to the AI provider. The app never calls an external AI provider directly, so no
/// provider keys live on the device and the provider can be changed without an app update.
/// </para>
/// <para>
/// Implementations never throw: switched-off features, missing internet, an unreachable backend,
/// cancellation and unexpected errors are all reported through <see cref="AiResult{T}.Status"/>.
/// </para>
/// </remarks>
public interface IAiService
{
    /// <summary>Checks whether the AI helpers are switched on and the backend is reachable.</summary>
    /// <returns><see cref="AiServiceStatus.Success"/> with <c>true</c> if requests can be sent.</returns>
    Task<AiResult<bool>> CheckAvailabilityAsync(CancellationToken cancellationToken = default);

    /// <summary>Suggests recall questions for a logged event or a day, e.g. "Wen hast du beim Arzt getroffen?".</summary>
    /// <param name="contextText">Text the questions are about.</param>
    Task<AiResult<IReadOnlyList<string>>> GenerateRecallQuestionsAsync(string contextText, CancellationToken cancellationToken = default);

    /// <summary>Rewrites a text in short, simple sentences.</summary>
    /// <param name="text">Text to simplify, e.g. a letter.</param>
    Task<AiResult<string>> SimplifyTextAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Cleans up a speech transcript (punctuation, filler words, misrecognized words).</summary>
    /// <param name="transcript">Raw text from speech recognition.</param>
    Task<AiResult<string>> ImproveSpeechTranscriptAsync(string transcript, CancellationToken cancellationToken = default);

    /// <summary>Recognizes the text on a photo of a letter, document or note (OCR).</summary>
    /// <param name="imageBytes">Encoded image, e.g. JPEG or PNG.</param>
    Task<AiResult<string>> ExtractTextFromImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default);
}
