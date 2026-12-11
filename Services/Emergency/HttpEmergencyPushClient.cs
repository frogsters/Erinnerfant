using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// <see cref="IEmergencyPushClient"/> posting help requests as JSON to the backend configured in <see cref="EmergencyPushOptions"/>.
/// </summary>
public sealed class HttpEmergencyPushClient : IEmergencyPushClient
{
    private readonly HttpClient _httpClient;
    private readonly EmergencyPushOptions _options;
    private readonly ILogger<HttpEmergencyPushClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpEmergencyPushClient"/> class.
    /// </summary>
    public HttpEmergencyPushClient(HttpClient httpClient, EmergencyPushOptions options, ILogger<HttpEmergencyPushClient> logger)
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
    public async Task<EmergencyPushResult> SendAsync(EmergencyPushMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (_options.BaseAddress is not { } baseAddress)
        {
            return EmergencyPushResult.NotConfigured;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.Timeout);
        try
        {
            using var response = await _httpClient
                .PostAsJsonAsync(new Uri(baseAddress, _options.AlertPath), ToPayload(message), timeout.Token)
                .ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return EmergencyPushResult.Accepted;
            }

            var statusCode = (int)response.StatusCode;
            _logger.LogWarning("Push backend refused help request {AlertId} with {StatusCode}", message.AlertId, statusCode);

            // Server errors and throttling are temporary; other client errors would fail again.
            return statusCode >= 500 || statusCode == 408 || statusCode == 429
                ? EmergencyPushResult.Unreachable
                : EmergencyPushResult.Rejected;
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "Push backend at {BaseAddress} is not reachable", baseAddress);
            return EmergencyPushResult.Unreachable;
        }
    }

    private static object ToPayload(EmergencyPushMessage message) => new
    {
        alertId = message.AlertId,
        createdAtUtc = message.CreatedAtUtc.ToUniversalTime(),
        senderName = message.SenderName,
        recipients = message.Recipients.Select(r => new { personId = r.PersonId, name = r.Name }),
        location = message.Location is { } location
            ? new
            {
                latitude = location.Coordinate.Latitude,
                longitude = location.Coordinate.Longitude,
                accuracyMeters = location.AccuracyMeters,
                timestampUtc = location.TimestampUtc.ToUniversalTime(),
                isLastKnown = location.IsLastKnown,
                mapUrl = string.Create(CultureInfo.InvariantCulture, $"https://maps.google.com/?q={location.Coordinate.Latitude:0.######},{location.Coordinate.Longitude:0.######}")
            }
            : null,
        message = message.Message
    };
}
