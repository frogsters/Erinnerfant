using System.Globalization;
using CommunityToolkit.Maui.Media;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Speech;

/// <summary>
/// <see cref="ISpeechToTextService"/> based on the CommunityToolkit.Maui platform speech recognizers.
/// </summary>
public sealed class ToolkitSpeechToTextService : ISpeechToTextService
{
    private readonly ISpeechToText _speechToText;
    private readonly ILogger<ToolkitSpeechToTextService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolkitSpeechToTextService"/> class.
    /// </summary>
    public ToolkitSpeechToTextService(ISpeechToText speechToText, ILogger<ToolkitSpeechToTextService> logger)
    {
        _speechToText = speechToText;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> RequestPermissionsAsync(CancellationToken cancellationToken = default) =>
        _speechToText.RequestPermissions(cancellationToken);

    /// <inheritdoc />
    public async Task<SpeechRecognitionResult> ListenAsync(
        CultureInfo culture,
        IProgress<string>? partialResult = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _speechToText.ListenAsync(culture, partialResult, cancellationToken);
            if (!result.IsSuccessful)
            {
                _logger.LogWarning(result.Exception, "Speech recognition failed");
            }

            return new SpeechRecognitionResult(result.IsSuccessful, result.Text?.Trim() ?? string.Empty);
        }
        catch (OperationCanceledException)
        {
            return SpeechRecognitionResult.Failed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Speech recognition threw");
            return SpeechRecognitionResult.Failed;
        }
    }
}
