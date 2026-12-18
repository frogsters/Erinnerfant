using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallLogService"/> on top of the <see cref="ICallHistory"/> of detected calls and the
/// <see cref="ICallNotificationService"/>.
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

    /// <summary>Number of detected calls the check looks at.</summary>
    public const int CheckedEntryCount = 5;

    /// <summary>Number of detected calls read for the list of recent calls.</summary>
    public const int RecentEntryCount = 30;

    /// <summary>Maximum number of device call log entries imported retroactively per sync (issue #132).</summary>
    public const int HistoryImportCount = 200;

    /// <summary>Two records for the same caller and direction within this window count as the same call.</summary>
    public static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(2);

    /// <summary>Only missed calls within this window are forwarded to the start-page missed-call banner on import.</summary>
    public static readonly TimeSpan MissedCallBannerWindow = TimeSpan.FromHours(24);

    private readonly ICallHistory _reader;
    private readonly ICallNotificationService _notifications;
    private readonly ICallRecordRepository _calls;
    private readonly IDatabaseService _database;
    private readonly IPersonRepository _people;
    private readonly IFeatureFlagService _features;
    private readonly IContactCallTracker _contactCalls;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CallLogService> _logger;
    private readonly IMissedCallNoticeService _missedCalls;
    private readonly ICallbackSuggestionService _callbacks;
    private readonly ISettingsService _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallLogService"/> class.
    /// </summary>
    public CallLogService(
        ICallHistory reader,
        ICallNotificationService notifications,
        ICallRecordRepository calls,
        IDatabaseService database,
        IPersonRepository people,
        IFeatureFlagService features,
        IContactCallTracker contactCalls,
        TimeProvider timeProvider,
        ILogger<CallLogService> logger,
        IMissedCallNoticeService missedCalls,
        ICallbackSuggestionService callbacks,
        ISettingsService settings)
    {
        _reader = reader;
        _notifications = notifications;
        _calls = calls;
        _database = database;
        _people = people;
        _features = features;
        _contactCalls = contactCalls;
        _timeProvider = timeProvider;
        _logger = logger;
        _missedCalls = missedCalls;
        _callbacks = callbacks;
        _settings = settings;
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
            _logger.LogDebug("Call check skipped: call detection not allowed");
            return new CallCheckResult(CallCheckStatus.NoAccess);
        }

        var entries = await _reader.GetRecentCallsAsync(CheckedEntryCount, cancellationToken);
        await RecordContactCallsAsync(entries);
        var newest = entries
            .Where(IsWorthANote)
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
            .Where(IsWorthANote)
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
    public async Task<int> SyncCallHistoryAsync(CancellationToken cancellationToken = default)
    {
        await _features.InitializeAsync(cancellationToken);
        if (!_features.IsEnabled(FeatureNames.CallLog) || !_reader.IsSupported || !_reader.HasAccess || !_reader.IsUsingDeviceCallLog)
        {
            return 0;
        }

        var entries = (await _reader.GetRecentCallsAsync(HistoryImportCount, cancellationToken))
            .Where(e => e.Direction != CallDirection.Unknown)
            .OrderBy(e => e.TimestampUtc)
            .ToList();
        if (entries.Count == 0)
        {
            return 0;
        }

        var existingById = await _calls.GetByExternalIdsAsync(entries.Select(e => e.ExternalCallId));
        var minUtc = entries[0].TimestampUtc - DuplicateWindow;
        var maxUtc = entries[^1].TimestampUtc + DuplicateWindow;
        var existingInRange = (await _calls.GetBetweenAsync(minUtc, maxUtc)).ToList();
        var people = await _people.GetPeopleAsync();
        var nowUtc = UtcNow;
        var imported = 0;

        foreach (var entry in entries)
        {
            if (existingById.ContainsKey(entry.ExternalCallId) || IsDuplicateOfExisting(entry, existingInRange))
            {
                continue;
            }

            var person = MatchPerson(people, entry.ContactName);
            var record = CallRecord.FromEntry(entry, person?.Id);
            if (await _calls.TryAddAsync(record))
            {
                imported++;
                existingInRange.Add(record);
                if (entry.Direction == CallDirection.Missed
                    && nowUtc - entry.TimestampUtc <= MissedCallBannerWindow)
                {
                    _missedCalls.RecordMissedCall(entry.TimestampUtc);
                }
            }
        }

        await RecordContactCallsAsync(entries);
        if (imported > 0)
        {
            _logger.LogInformation("Imported {Count} call history entries from the device call log", imported);
        }

        return imported;
    }

    /// <inheritdoc />
    public async Task CheckPendingCallAsync()
    {
        try
        {
            var result = await CheckForNewCallAsync();
            _logger.LogDebug("Pending call check: {Status}", result.Status);
            await SyncCallHistoryAsync();
            await RecordUnansweredDetectedCallsAsync();
            await _callbacks.RefreshAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checking for a pending call failed");
        }
    }

    /// <summary>
    /// Without the device call log, stores the missed and unanswered calls the app detected itself, so callback
    /// suggestions (issue #153) see them too. Does nothing while the device call log is imported, which already has them.
    /// </summary>
    private async Task RecordUnansweredDetectedCallsAsync()
    {
        if (_reader.IsUsingDeviceCallLog)
        {
            return;
        }

        var entries = (await _reader.GetRecentCallsAsync(HistoryImportCount))
            .Where(e => e.Direction != CallDirection.Unknown && !e.IsCompletedConversation)
            .ToList();
        if (entries.Count == 0)
        {
            return;
        }

        var existing = await _calls.GetByExternalIdsAsync(entries.Select(e => e.ExternalCallId));
        var people = await _people.GetPeopleAsync();
        foreach (var entry in entries.Where(e => !existing.ContainsKey(e.ExternalCallId)))
        {
            await _calls.TryAddAsync(CallRecord.FromEntry(entry, MatchPerson(people, entry.ContactName)?.Id));
        }
    }

    private static bool IsDuplicateOfExisting(CallLogEntry entry, IReadOnlyList<CallRecord> existing)
    {
        var entryKey = PhoneNumberMatcher.GetMatchKey(entry.PhoneNumber);
        var entryName = entry.ContactName?.Trim();
        foreach (var record in existing)
        {
            if (record.Direction != entry.Direction)
            {
                continue;
            }

            if (Math.Abs((record.TimestampUtc - entry.TimestampUtc).TotalSeconds) > DuplicateWindow.TotalSeconds)
            {
                continue;
            }

            var recordKey = PhoneNumberMatcher.GetMatchKey(record.PhoneNumber);
            if (entryKey is not null && recordKey is not null)
            {
                if (string.Equals(entryKey, recordKey, StringComparison.Ordinal))
                {
                    return true;
                }

                continue;
            }

            if (!string.IsNullOrEmpty(entryName)
                && string.Equals(entryName, record.ContactName?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A conversation gets a note or note reminder unless it was very short (issue #153).</summary>
    private bool IsWorthANote(CallLogEntry entry) =>
        entry.IsCompletedConversation && !CallRules.IsShortConversation(CallRules.GetOutcome(entry), entry.DurationSeconds, _settings.Current.ShortCallSeconds);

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
