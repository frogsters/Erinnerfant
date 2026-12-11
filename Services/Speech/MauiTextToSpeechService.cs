using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Speech;

/// <summary>
/// <see cref="ITextToSpeechService"/> on the device's speech engine, preferring a German voice.
/// </summary>
public sealed class MauiTextToSpeechService : ITextToSpeechService
{
    private readonly ITextToSpeech _textToSpeech;
    private readonly ILogger<MauiTextToSpeechService> _logger;
    private Locale? _germanLocale;
    private bool _localeResolved;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiTextToSpeechService"/> class.
    /// </summary>
    public MauiTextToSpeechService(ITextToSpeech textToSpeech, ILogger<MauiTextToSpeechService> logger)
    {
        _textToSpeech = textToSpeech;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> SpeakAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        try
        {
            var options = new SpeechOptions { Locale = await GetGermanLocaleAsync() };
            await _textToSpeech.SpeakAsync(text, options, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading a text aloud failed");
            return false;
        }
    }

    private async Task<Locale?> GetGermanLocaleAsync()
    {
        if (!_localeResolved)
        {
            var locales = await _textToSpeech.GetLocalesAsync();
            _germanLocale = locales.FirstOrDefault(l => l.Language == "de" && l.Country == "AT")
                ?? locales.FirstOrDefault(l => l.Language == "de");
            _localeResolved = true;
        }

        return _germanLocale;
    }
}
