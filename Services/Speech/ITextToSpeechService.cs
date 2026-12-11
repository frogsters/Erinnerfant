namespace Erinnerfant.Services.Speech;

/// <summary>
/// Reads texts aloud, e.g. the level briefing of a game for players who prefer to listen (issue #26).
/// </summary>
public interface ITextToSpeechService
{
    /// <summary>Reads <paramref name="text"/> aloud in German and completes when it is finished or cancelled.</summary>
    /// <param name="text">The text to read.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <returns><c>false</c> if the device cannot read aloud.</returns>
    Task<bool> SpeakAsync(string text, CancellationToken cancellationToken = default);
}
