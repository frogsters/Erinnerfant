using System.Globalization;
using CommunityToolkit.Maui.Media;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Speech;

/// <summary>
/// <see cref="ISpeechToTextService"/> based on the CommunityToolkit.Maui platform speech recognizers.
/// </summary>
public sealed class ToolkitSpeechToTextService : ISpeechToTextService
{
    // Seniors often pause while thinking; stop only after a generous silence.
    private static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(4);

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
        var completion = new TaskCompletionSource<SpeechToTextResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e) =>
            partialResult?.Report(e.RecognitionResult);

        void OnCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e) =>
            completion.TrySetResult(e.RecognitionResult);

        _speechToText.RecognitionResultUpdated += OnUpdated;
        _speechToText.RecognitionResultCompleted += OnCompleted;
        try
        {
            var options = new SpeechToTextOptions
            {
                Culture = culture,
                ShouldReportPartialResults = partialResult is not null,
                AutoStopSilenceTimeout = SilenceTimeout
            };
            await _speechToText.StartListenAsync(options, cancellationToken);

            // Stopping on cancellation still raises RecognitionResultCompleted with the text so far.
            await using var registration = cancellationToken.Register(
                () => _ = _speechToText.StopListenAsync(CancellationToken.None));

            var result = await completion.Task;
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
        finally
        {
            _speechToText.RecognitionResultUpdated -= OnUpdated;
            _speechToText.RecognitionResultCompleted -= OnCompleted;
        }
    }
}
