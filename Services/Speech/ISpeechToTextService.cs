using System.Globalization;

namespace Erinnerfant.Services.Speech;

/// <summary>
/// Converts spoken language into text.
/// </summary>
public interface ISpeechToTextService
{
    /// <summary>Requests microphone and speech recognition permissions.</summary>
    /// <returns><c>true</c> if all permissions are granted.</returns>
    Task<bool> RequestPermissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Listens until the speaker pauses or <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <param name="culture">Language to recognize.</param>
    /// <param name="partialResult">Receives intermediate results while speaking.</param>
    /// <param name="cancellationToken">Cancels listening; the text recognized so far is returned.</param>
    Task<SpeechRecognitionResult> ListenAsync(
        CultureInfo culture,
        IProgress<string>? partialResult = null,
        CancellationToken cancellationToken = default);
}
