using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Network;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Default <see cref="IEmergencyAlertDispatcher"/>: stores every request in SQLite first, so it is never lost,
/// then hands it to the push backend.
/// </summary>
public sealed class EmergencyAlertDispatcher : IEmergencyAlertDispatcher
{
    private readonly IPersonRepository _people;
    private readonly IEmergencyAlertRepository _alerts;
    private readonly IEmergencyPushClient _push;
    private readonly IConnectivityChecker _connectivity;
    private readonly EmergencyOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EmergencyAlertDispatcher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyAlertDispatcher"/> class.
    /// </summary>
    public EmergencyAlertDispatcher(
        IPersonRepository people,
        IEmergencyAlertRepository alerts,
        IEmergencyPushClient push,
        IConnectivityChecker connectivity,
        EmergencyOptions options,
        TimeProvider timeProvider,
        ILogger<EmergencyAlertDispatcher> logger)
    {
        _people = people;
        _alerts = alerts;
        _push = push;
        _connectivity = connectivity;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<EmergencyDispatchResult> DispatchAsync(EmergencyLocation? location, string? message, CancellationToken cancellationToken = default)
    {
        var alert = new EmergencyAlertRecord
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            Latitude = location?.Coordinate.Latitude,
            Longitude = location?.Coordinate.Longitude,
            AccuracyMeters = location?.AccuracyMeters,
            LocationTimestampUtc = location?.TimestampUtc.UtcDateTime,
            IsLastKnownLocation = location?.IsLastKnown ?? false,
            Message = message,
            Status = EmergencyAlertStatus.Pending
        };

        try
        {
            var people = await _people.GetPeopleAsync().ConfigureAwait(false);
            var recipients = people
                .Where(p => p.Role == PersonRole.Admin)
                .Select(p => new EmergencyPushRecipient(p.Id, p.Name))
                .ToList();
            alert.RecipientIds = string.Join(',', recipients.Select(r => r.PersonId));

            if (recipients.Count == 0)
            {
                _logger.LogWarning("Help request {AlertId} has no admin contact to notify", alert.Id);
                alert.Status = EmergencyAlertStatus.NoRecipients;
                await TrySaveAsync(alert).ConfigureAwait(false);
                return ToResult(alert, recipients.Count);
            }

            await TrySaveAsync(alert).ConfigureAwait(false);
            var sender = people.FirstOrDefault(p => p.IsPrimaryUser)?.Name;
            alert.Status = await SendAsync(new EmergencyPushMessage(alert.Id, _timeProvider.GetUtcNow(), sender, recipients, location, message), cancellationToken)
                .ConfigureAwait(false);
            alert.SentAtUtc = alert.Status == EmergencyAlertStatus.Sent ? _timeProvider.GetUtcNow().UtcDateTime : null;
            await TrySaveAsync(alert).ConfigureAwait(false);

            _logger.LogInformation(
                "Help request {AlertId} for {RecipientCount} admin contacts: {Status} (location: {HasLocation})",
                alert.Id, recipients.Count, alert.Status, alert.HasLocation);
            return ToResult(alert, recipients.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Dispatching help request {AlertId} failed", alert.Id);
            alert.Status = EmergencyAlertStatus.Failed;
            await TrySaveAsync(alert).ConfigureAwait(false);
            return ToResult(alert, CountRecipients(alert));
        }
    }

    /// <inheritdoc />
    public async Task<int> RetryQueuedAsync(CancellationToken cancellationToken = default)
    {
        if (!_push.IsConfigured || !_connectivity.HasInternetAccess)
        {
            return 0;
        }

        try
        {
            var since = _timeProvider.GetUtcNow().UtcDateTime - _options.QueuedAlertLifetime;
            var queued = await _alerts.GetQueuedAsync(since).ConfigureAwait(false);
            if (queued.Count == 0)
            {
                return 0;
            }

            var people = await _people.GetPeopleAsync().ConfigureAwait(false);
            var sender = people.FirstOrDefault(p => p.IsPrimaryUser)?.Name;
            var delivered = 0;
            foreach (var alert in queued)
            {
                var ids = alert.RecipientIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToHashSet();
                var recipients = people.Where(p => ids.Contains(p.Id)).Select(p => new EmergencyPushRecipient(p.Id, p.Name)).ToList();
                if (recipients.Count == 0)
                {
                    continue;
                }

                var message = new EmergencyPushMessage(
                    alert.Id, AsUtc(alert.CreatedAtUtc), sender, recipients, ToLocation(alert), alert.Message);
                alert.Status = await SendAsync(message, cancellationToken).ConfigureAwait(false);
                if (alert.Status == EmergencyAlertStatus.Sent)
                {
                    alert.SentAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    delivered++;
                }

                await TrySaveAsync(alert).ConfigureAwait(false);
            }

            _logger.LogInformation("Delivered {Delivered} of {Queued} queued help requests", delivered, queued.Count);
            return delivered;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Resending queued help requests failed");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task MarkCallPlacedAsync(Guid alertId)
    {
        try
        {
            var alert = await _alerts.GetAsync(alertId).ConfigureAwait(false);
            if (alert is not null)
            {
                alert.IsCallPlaced = true;
                await _alerts.SaveAsync(alert).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Noting the emergency call on help request {AlertId} failed", alertId);
        }
    }

    private async Task<EmergencyAlertStatus> SendAsync(EmergencyPushMessage message, CancellationToken cancellationToken)
    {
        if (!_push.IsConfigured)
        {
            _logger.LogWarning("No push backend configured: help request {AlertId} is kept on the device", message.AlertId);
            return EmergencyAlertStatus.QueuedOffline;
        }

        if (!_connectivity.HasInternetAccess)
        {
            _logger.LogWarning("No internet: help request {AlertId} is kept on the device", message.AlertId);
            return EmergencyAlertStatus.QueuedOffline;
        }

        return await _push.SendAsync(message, cancellationToken).ConfigureAwait(false) switch
        {
            EmergencyPushResult.Accepted => EmergencyAlertStatus.Sent,
            EmergencyPushResult.NotConfigured or EmergencyPushResult.Unreachable => EmergencyAlertStatus.QueuedOffline,
            _ => EmergencyAlertStatus.Failed
        };
    }

    /// <summary>Saves the request; a storage problem must never stop the request from being sent.</summary>
    private async Task TrySaveAsync(EmergencyAlertRecord alert)
    {
        try
        {
            await _alerts.SaveAsync(alert).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Storing help request {AlertId} failed", alert.Id);
        }
    }

    private static EmergencyLocation? ToLocation(EmergencyAlertRecord alert) =>
        alert is { Latitude: { } latitude, Longitude: { } longitude }
            ? new EmergencyLocation(
                new GeoCoordinate(latitude, longitude),
                alert.AccuracyMeters,
                AsUtc(alert.LocationTimestampUtc ?? alert.CreatedAtUtc),
                alert.IsLastKnownLocation)
            : null;

    private static DateTimeOffset AsUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static int CountRecipients(EmergencyAlertRecord alert) =>
        alert.RecipientIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Length;

    private static EmergencyDispatchResult ToResult(EmergencyAlertRecord alert, int recipientCount) =>
        new(alert.Status, alert.Id, recipientCount, alert.HasLocation);
}
