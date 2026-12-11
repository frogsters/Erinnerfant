using Erinnerfant.Data;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Default <see cref="IRawDataRetentionService"/> following <see cref="RawDataRetentionPolicy"/>.
/// </summary>
public sealed class RawDataRetentionService : IRawDataRetentionService
{
    private readonly ILocationHistoryRepository _history;
    private readonly IPlaceTrackingSettingsStore _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RawDataRetentionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RawDataRetentionService"/> class.
    /// </summary>
    public RawDataRetentionService(
        ILocationHistoryRepository history,
        IPlaceTrackingSettingsStore settings,
        TimeProvider timeProvider,
        ILogger<RawDataRetentionService> logger)
    {
        _history = history;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public async Task<int> PurgeIfDueAsync()
    {
        var settings = await _settings.GetAsync();
        return RawDataRetentionPolicy.IsPurgeDue(settings.LastPurgeUtc, UtcNow) ? await PurgeAsync() : 0;
    }

    /// <inheritdoc />
    public async Task<int> PurgeAsync()
    {
        var now = UtcNow;
        var settings = await _settings.GetAsync();
        var retention = RawDataRetentionPolicy.Normalize(settings.Retention);
        var purged = await _history.PurgeTripsEndedBeforeAsync(RawDataRetentionPolicy.GetCutoffUtc(now, retention));
        await _settings.UpdateAsync(s => s.LastPurgeUtc = now);

        if (purged > 0)
        {
            _logger.LogInformation("Deleted {Count} raw trips older than {Months} months", purged, (int)retention);
        }

        return purged;
    }
}
