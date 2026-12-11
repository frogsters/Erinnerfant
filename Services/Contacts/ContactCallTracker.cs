using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactCallTracker"/>: matches calls with the <see cref="ContactMatcher"/>, looking up
/// candidate numbers through the indexed <see cref="ContactPhoneNumber.MatchKey"/>. Only calls of at least
/// <see cref="AppSettings.MinimumCallSeconds"/> count as contacted, and calls the admin excluded from scoring are ignored.
/// </summary>
public sealed class ContactCallTracker : IContactCallTracker
{
    /// <summary>Number of device call log entries <see cref="RefreshAsync"/> looks at.</summary>
    public const int RefreshEntryCount = 500;

    /// <summary>Stored calls older than this are not looked at by <see cref="RefreshAsync"/>.</summary>
    public static readonly TimeSpan RefreshPeriod = TimeSpan.FromDays(365);

    private readonly IContactRepository _contacts;
    private readonly ICallRecordRepository _calls;
    private readonly ICallLogReader _callLog;
    private readonly ISettingsService _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactCallTracker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactCallTracker"/> class.
    /// </summary>
    public ContactCallTracker(
        IContactRepository contacts,
        ICallRecordRepository calls,
        ICallLogReader callLog,
        ISettingsService settings,
        TimeProvider timeProvider,
        ILogger<ContactCallTracker> logger)
    {
        _contacts = contacts;
        _calls = calls;
        _callLog = callLog;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> RecordCallsAsync(IEnumerable<ContactCall> calls)
    {
        ArgumentNullException.ThrowIfNull(calls);
        try
        {
            var minimumSeconds = _settings.Current.MinimumCallSeconds;
            var latestByContact = await MatchAsync(calls.Where(c => c.CountsAsContacted(minimumSeconds)).ToList());
            var updated = 0;
            foreach (var (contactId, calledAtUtc) in latestByContact)
            {
                if (await _contacts.UpdateLastCalledAsync(contactId, calledAtUtc))
                {
                    updated++;
                }
            }

            if (updated > 0)
            {
                _logger.LogDebug("Last call updated for {Count} contacts", updated);
            }

            return updated;
        }
        catch (Exception ex)
        {
            // The last call only feeds gentle reminders: it must never break recording a call.
            _logger.LogError(ex, "Updating the last call of contacts failed");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task<int> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var calls = new List<ContactCall>();
        try
        {
            var since = _timeProvider.GetUtcNow().UtcDateTime - RefreshPeriod;
            calls.AddRange((await _calls.GetSinceAsync(since)).Where(r => !r.IsExcludedFromScoring).Select(ContactCall.FromRecord));
            if (_callLog.IsSupported && _callLog.HasAccess)
            {
                var entries = await _callLog.GetRecentCallsAsync(RefreshEntryCount, cancellationToken);
                calls.AddRange(entries.Where(e => e.IsCompletedConversation).Select(ContactCall.FromEntry));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading calls for the last call of contacts failed");
        }

        return await RecordCallsAsync(calls);
    }

    private async Task<Dictionary<Guid, DateTime>> MatchAsync(IReadOnlyList<ContactCall> calls)
    {
        var latest = new Dictionary<Guid, DateTime>();
        if (calls.Count == 0)
        {
            return latest;
        }

        var keys = calls.Select(c => PhoneNumberMatcher.GetMatchKey(c.PhoneNumber)).OfType<string>().ToList();
        var numbers = await _contacts.FindPhoneNumbersAsync(keys);
        var contacts = calls.Any(c => ContactMatcher.NeedsNameMatch(c.PhoneNumber, c.ContactName))
            ? await _contacts.GetContactsAsync()
            : [];
        var matcher = new ContactMatcher(numbers, contacts);

        foreach (var call in calls)
        {
            foreach (var contactId in matcher.Match(call.PhoneNumber, call.ContactName))
            {
                if (!latest.TryGetValue(contactId, out var known) || call.TimestampUtc > known)
                {
                    latest[contactId] = call.TimestampUtc;
                }
            }
        }

        return latest;
    }
}
