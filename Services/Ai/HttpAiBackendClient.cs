using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Ai;

/// <summary>
/// <see cref="IAiBackendClient"/> talking HTTPS to the Erinnerfant backend configured in <see cref="AiBackendOptions"/>.
/// </summary>
public sealed class HttpAiBackendClient : IAiBackendClient
{
    private readonly HttpClient _httpClient;
    private readonly AiBackendOptions _options;
    private readonly ILogger<HttpAiBackendClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpAiBackendClient"/> class.
    /// </summary>
    public HttpAiBackendClient(HttpClient httpClient, AiBackendOptions options, ILogger<HttpAiBackendClient> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsConfigured => _options.BaseAddress is not null;

    /// <inheritdoc />
    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken = default)
    {
        if (_options.BaseAddress is not { } baseAddress)
        {
            return false;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.ReachabilityTimeout);
        try
        {
            using var response = await _httpClient
                .GetAsync(new Uri(baseAddress, _options.HealthPath), HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI backend health check returned {StatusCode}", (int)response.StatusCode);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "AI backend at {BaseAddress} is not reachable", baseAddress);
            return false;
        }
    }
}
