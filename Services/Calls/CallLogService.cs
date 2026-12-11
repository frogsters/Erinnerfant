using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallLogService"/> on top of the platform's <see cref="ICallLogReader"/>,
/// <see cref="ICallNotificationService"/> and <see cref="ICallMonitorScheduler"/>.
/// </summary>
/// <remarks>
/// Only answered or made calls with talk time get a notification, and only if they ended within
/// <see cref="NotificationWindow"/>, so switching the feature on never notifies about old calls.
/// Every conversation seen is also passed to the <see cref="IContactCallTracker"/> for the contacts' last call.
/// </remarks>
public sealed class CallLogService : ICallLogService
{
    /// <summary>Calls that ended longer ago than this get no notification.</summary>
    public static readonly TimeSpan NotificationWindow = TimeSpan.FromHours(2);

    /// <summary>Number of call log entries the background check looks at.</summary>
    public const int CheckedEntryCount = 5;

    /// <summary>Number of call log entries read for the list of recent calls.</summary>
    public const int RecentEntryCount = 30;

    private readonly ICallLogReader _reader;
    private readonly ICallNotificationService _notifications;
    private readonly ICallMonitorScheduler _scheduler;
    private readonly ICallRecordRepository _calls;
    private readonly IDatabaseService _database;
    private readonly IPersonRepository _people;
    private readonly IRecallService _recallService;
    private readonly IFeatureFlagService _features;
    private readonly IContactCallTracker _contactCalls;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CallLogService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallLogService"/> class.
    /// </summary>
    public CallLogService(
        ICallLogReader reader,
        ICallNotificationService notifications,
        ICallMonitorScheduler scheduler,
        ICallRecordRepository calls,
        IDatabaseService database,
        IPersonRepository people,
        IRecallService recallService,
        IFeatureFlagService features,
        IContactCallTracker contactCalls,
        TimeProvider timeProvider,
        ILogger<CallLogService> logger)
    {
        _reader = reader;
        _notifications = notifications;
        _scheduler = scheduler;
        _calls = calls;
        _database = database;
        _people = people;
        _recallService = recallService;
        _features = features;
        _contactCalls = contactCalls;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public bool IsCallLogSupported => _reader.IsSupported;

    /// <inheritdoc />
    public bool HasCallLogAccess => _reader.IsSupported && _reader.HasAccess;

    /// <inheritdoc />
    public async Task<CallCheckResult> CheckForNewCallAsync(CancellationToken cancellationToken = default)
    {
        // The background job may run without UI, before anything else loaded the flags.
        await _features.InitializeAsync(cancellationToken);
        if (!_features.IsEnabled(FeatureNames.CallLog))
        {
            return new CallCheckResult(CallCheckStatus.FeatureDisabled);
        }

        if (!_reader.IsSupported)
        {
            return new CallCheckResult(CallCheckStatus.Unsupported);
        }

        if (!_reader.HasAccess)
        {
            _logger.LogDebug("Call log check skipped: permission not granted");
            return new CallCheckResult(CallCheckStatus.NoAccess);
        }

        var entries = await _reader.GetRecentCallsAsync(CheckedEntryCount, cancellationToken);
        await RecordContactCallsAsync(entries);
        var newest = entries
            .Where(e => e.IsCompletedConversation)
            .MaxBy(e => e.TimestampUtc);
        if (newest is null || UtcNow - newest.EndedAtUtc > NotificationWindow)
        {
            return new CallCheckResult(CallCheckStatus.NoNewCall);
        }

        if (await _calls.GetByExternalIdAsync(newest.ExternalCallId) is not null)
        {
            return new CallCheckResult(CallCheckStatus.AlreadyProcessed);
        }

        if (!_notifications.CanNotify)
        {
            // Not recorded, so the call is still announced if notifications are allowed within the window.
            _logger.LogInformation("New call {CallId} found, but notifications are not allowed", newest.ExternalCallId);
            return new CallCheckResult(CallCheckStatus.NotificationsUnavailable);
        }

        var person = await FindPersonAsync(newest.ContactName);
        var call = CallRecord.FromEntry(newest, person?.Id);
        call.NotifiedAtUtc = UtcNow;
        if (!await _calls.TryAddAsync(call))
        {
            return new CallCheckResult(CallCheckStatus.AlreadyProcessed);
        }

        try
        {
            await _notifications.ShowCallNoteRequestAsync(call, CallerNames.Resolve(person?.Name, call.ContactName, call.PhoneNumber));
        }
        catch (Exception ex)
        {
            // The call stays recorded: a broken notification must not turn into a notification loop.
            _logger.LogError(ex, "Showing the notification for call {CallRecordId} failed", call.Id);
            return new CallCheckResult(CallCheckStatus.NotificationFailed, call);
        }

        _logger.LogInformation("Notification shown for call {CallRecordId}", call.Id);
        return new CallCheckResult(CallCheckStatus.Notified, call);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecentCall>> GetRecentCallsAsync(CancellationToken cancellationToken = default)
    {
        if (!HasCallLogAccess)
        {
            return Array.Empty<RecentCall>();
        }

        var entries = (await _reader.GetRecentCallsAsync(RecentEntryCount, cancellationToken))
            .Where(e => e.IsCompletedConversation)
            .OrderByDescending(e => e.TimestampUtc)
            .ToList();
        if (entries.Count == 0)
        {
            return Array.Empty<RecentCall>();
        }

        await RecordContactCallsAsync(entries);

        var records = await _calls.GetByExternalIdsAsync(entries.Select(e => e.ExternalCallId));
        var people = await _people.GetPeopleAsync();
        var result = new List<RecentCall>(entries.Count);
        foreach (var entry in entries)
        {
            records.TryGetValue(entry.ExternalCallId, out var record);
            var person = record?.PersonId is { } personId
                ? people.FirstOrDefault(p => p.Id == personId)
                : MatchPerson(people, entry.ContactName);
            var hasNote = record is not null
                && await _database.GetEventBySourceReferenceAsync(EventSource.CallLog, record.Id) is not null;
            result.Add(new RecentCall(entry, person, hasNote));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<CallRecord> TrackCallAsync(CallLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var existing = await _calls.GetByExternalIdAsync(entry.ExternalCallId);
        if (existing is not null)
        {
            return existing;
        }

        var person = await FindPersonAsync(entry.ContactName);
        var call = CallRecord.FromEntry(entry, person?.Id);
        if (await _calls.TryAddAsync(call))
        {
            await RecordContactCallsAsync([entry]);
            return call;
        }

        // Added concurrently by the background check.
        return await _calls.GetByExternalIdAsync(entry.ExternalCallId)
            ?? throw new InvalidOperationException($"Call {entry.ExternalCallId} could not be recorded.");
    }

    /// <inheritdoc />
    public async Task<CallNoteDraft?> GetCallNoteDraftAsync(Guid callRecordId)
    {
        var call = await _calls.GetAsync(callRecordId);
        if (call is null)
        {
            return null;
        }

        var person = call.PersonId is { } personId ? await _people.GetPersonAsync(personId) : null;
        var note = await _database.GetEventBySourceReferenceAsync(EventSource.CallLog, call.Id);
        return new CallNoteDraft(call, person, note?.Title);
    }

    /// <inheritdoc />
    public async Task<Person?> FindPersonAsync(string? contactName)
    {
        if (string.IsNullOrWhiteSpace(contactName))
        {
            return null;
        }

        return MatchPerson(await _people.GetPeopleAsync(), contactName);
    }

    /// <inheritdoc />
    public async Task<Event> SaveCallNoteAsync(Guid callRecordId, Guid? personId, string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);

        var call = await _calls.GetAsync(callRecordId)
            ?? throw new KeyNotFoundException($"Call {callRecordId} does not exist.");
        var person = personId is { } id
            ? await _people.GetPersonAsync(id) ?? throw new KeyNotFoundException($"Person {id} does not exist.")
            : null;

        if (call.PersonId != person?.Id)
        {
            call.PersonId = person?.Id;
            await _calls.SaveAsync(call);
        }

        var title = string.Format(
            AppResources.CallEventTitleFormat,
            CallerNames.Resolve(person?.Name, call.ContactName, call.PhoneNumber),
            note.Trim());

        var evt = await _database.GetEventBySourceReferenceAsync(EventSource.CallLog, call.Id);
        if (evt is not null)
        {
            evt.Title = title;
            evt.PersonId = person?.Id;
            await _database.UpdateEventAsync(evt);
            _logger.LogInformation("Note {EventId} on call {CallRecordId} updated", evt.Id, call.Id);
        }
        else
        {
            evt = new Event
            {
                Id = Guid.NewGuid(),
                Date = TimeZoneInfo.ConvertTimeFromUtc(call.TimestampUtc, _timeProvider.LocalTimeZone).Date,
                LoggedAtUtc = call.TimestampUtc,
                Title = title,
                Source = EventSource.CallLog,
                SourceReferenceId = call.Id,
                PersonId = person?.Id,
                CreatedByPersonId = (await _people.GetPrimaryPersonAsync())?.Id ?? Guid.Empty
            };
            await _database.SaveEventAsync(evt);
            await _recallService.ScheduleForNewEventAsync(evt);
            _logger.LogInformation("Note {EventId} on call {CallRecordId} saved", evt.Id, call.Id);
        }

        DismissNotification(call.Id);
        return evt;
    }

    /// <inheritdoc />
    public async Task<Event> SaveManualCallNoteAsync(ManualCallNote note)
    {
        ArgumentNullException.ThrowIfNull(note);
        ArgumentException.ThrowIfNullOrWhiteSpace(note.Note);

        var call = new CallRecord
        {
            Id = Guid.NewGuid(),
            ContactName = string.IsNullOrWhiteSpace(note.ContactName) ? null : note.ContactName.Trim(),
            Direction = note.Direction,
            TimestampUtc = UtcNow,
            PersonId = note.PersonId
        };
        await _calls.SaveAsync(call);
        _logger.LogInformation("Manual call {CallRecordId} recorded", call.Id);

        var personName = note.PersonId is { } personId ? (await _people.GetPersonAsync(personId))?.Name : null;
        await _contactCalls.RecordCallsAsync([new ContactCall(null, call.ContactName ?? personName, call.TimestampUtc)]);

        return await SaveCallNoteAsync(call.Id, note.PersonId, note.Note);
    }

    /// <inheritdoc />
    public async Task SyncMonitoringAsync()
    {
        try
        {
            await _features.InitializeAsync();
            if (_features.IsEnabled(FeatureNames.CallLog) && HasCallLogAccess)
            {
                _scheduler.Schedule();
                _logger.LogDebug("Call log monitoring scheduled");
            }
            else
            {
                _scheduler.Cancel();
                _logger.LogDebug("Call log monitoring cancelled");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating the call log monitoring failed");
        }
    }

    private Task RecordContactCallsAsync(IEnumerable<CallLogEntry> entries) =>
        _contactCalls.RecordCallsAsync(entries.Where(e => e.IsCompletedConversation).Select(ContactCall.FromEntry));

    private static Person? MatchPerson(IEnumerable<Person> people, string? contactName)
    {
        var name = contactName?.Trim();
        return string.IsNullOrEmpty(name)
            ? null
            : people.FirstOrDefault(p => string.Equals(p.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
    }

    private void DismissNotification(Guid callRecordId)
    {
        try
        {
            _notifications.Cancel(callRecordId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Removing the notification of call {CallRecordId} failed", callRecordId);
        }
    }
}
