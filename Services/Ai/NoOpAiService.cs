using System.Runtime.CompilerServices;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Network;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Ai;

/// <summary>
/// Placeholder <see cref="IAiService"/> until the Erinnerfant backend offers AI endpoints: it performs all
/// checks a real implementation needs, but processes nothing.
/// </summary>
/// <remarks>
/// Each call checks, in this order, the feature flags (<see cref="FeaturePackageNames.AiHelper"/> and the
/// requested feature, both off by default), internet access and the reachability of the backend. If all
/// pass, the request is still reported as <see cref="AiServiceStatus.Unavailable"/>, because the stub does
/// not send it. Nothing ever throws.
/// </remarks>
public sealed class NoOpAiService : IAiService
{
    private readonly IFeatureFlagService _features;
    private readonly IConnectivityChecker _connectivity;
    private readonly IAiBackendClient _backend;
    private readonly ILogger<NoOpAiService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="NoOpAiService"/> class.
    /// </summary>
    public NoOpAiService(
        IFeatureFlagService features,
        IConnectivityChecker connectivity,
        IAiBackendClient backend,
        ILogger<NoOpAiService> logger)
    {
        _features = features;
        _connectivity = connectivity;
        _backend = backend;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<AiResult<bool>> CheckAvailabilityAsync(CancellationToken cancellationToken = default) =>
        RunAsync(featureName: null, isInputPresent: true, () => AiResult<bool>.Success(true), cancellationToken);

    /// <inheritdoc />
    public Task<AiResult<IReadOnlyList<string>>> GenerateRecallQuestionsAsync(string contextText, CancellationToken cancellationToken = default) =>
        RunAsync(FeatureNames.AiGenerateQuestions, !string.IsNullOrWhiteSpace(contextText), NotProcessed<IReadOnlyList<string>>, cancellationToken);

    /// <inheritdoc />
    public Task<AiResult<string>> SimplifyTextAsync(string text, CancellationToken cancellationToken = default) =>
        RunAsync(FeatureNames.AiSimplifyText, !string.IsNullOrWhiteSpace(text), NotProcessed<string>, cancellationToken);

    /// <inheritdoc />
    public Task<AiResult<string>> ImproveSpeechTranscriptAsync(string transcript, CancellationToken cancellationToken = default) =>
        RunAsync(FeatureNames.AiImproveSpeech, !string.IsNullOrWhiteSpace(transcript), NotProcessed<string>, cancellationToken);

    /// <inheritdoc />
    public Task<AiResult<string>> ExtractTextFromImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default) =>
        RunAsync(FeatureNames.AiOcr, imageBytes is { Length: > 0 }, NotProcessed<string>, cancellationToken);

    private static AiResult<T> NotProcessed<T>() =>
        AiResult<T>.Failure(AiServiceStatus.Unavailable, AppResources.AiStatusNotYetAvailable);

    /// <summary>Runs the checks shared by all operations and returns <paramref name="onAvailable"/> if they pass.</summary>
    /// <param name="featureName">The AI feature to check, or <c>null</c> to check only the package.</param>
    /// <param name="isInputPresent">Whether the caller passed usable input.</param>
    /// <param name="onAvailable">Produces the result once the backend is known to be reachable.</param>
    /// <param name="cancellationToken">Cancels the reachability check.</param>
    private async Task<AiResult<T>> RunAsync<T>(
        string? featureName,
        bool isInputPresent,
        Func<AiResult<T>> onAvailable,
        CancellationToken cancellationToken,
        [CallerMemberName] string operation = "")
    {
        try
        {
            if (!_features.IsPackageEnabled(FeaturePackageNames.AiHelper)
                || (featureName is not null && !_features.IsEnabled(featureName)))
            {
                _logger.LogDebug("{Operation} skipped: AI feature is switched off", operation);
                return AiResult<T>.Failure(AiServiceStatus.Disabled, AppResources.AiStatusDisabled);
            }

            if (!isInputPresent)
            {
                _logger.LogWarning("{Operation} called without input", operation);
                return AiResult<T>.Failure(AiServiceStatus.Error, AppResources.AiStatusError);
            }

            if (!_connectivity.HasInternetAccess)
            {
                _logger.LogInformation("{Operation} skipped: no internet access", operation);
                return AiResult<T>.Failure(AiServiceStatus.Offline, AppResources.AiStatusOffline);
            }

            if (!_backend.IsConfigured || !await _backend.IsReachableAsync(cancellationToken).ConfigureAwait(false))
            {
                _logger.LogInformation("{Operation} skipped: AI backend is not configured or not reachable", operation);
                return AiResult<T>.Failure(AiServiceStatus.Unavailable, AppResources.AiStatusUnavailable);
            }

            return onAvailable();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("{Operation} canceled", operation);
            return AiResult<T>.Failure(AiServiceStatus.Unavailable, AppResources.AiStatusUnavailable);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Operation} failed", operation);
            return AiResult<T>.Failure(AiServiceStatus.Error, AppResources.AiStatusError);
        }
    }
}
