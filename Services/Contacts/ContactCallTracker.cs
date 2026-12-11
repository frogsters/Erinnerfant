using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactCallTracker"/>: matches numbers with <see cref="PhoneNumberMatcher"/> through
/// the indexed <see cref="ContactPhoneNumber.MatchKey"/>.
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
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactCallTracker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactCallTracker"/> class.
    /// </summary>
    public ContactCallTracker(
        IContactRepository contacts,
        ICallRecordRepository calls,
        ICallLogReader callLog,
        TimeProvider timeProvider,
        ILogger<ContactCallTracker> logger)
    {
        _contacts = contacts;
        _calls = calls;
        _callLog = callLog;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> RecordCallsAsync(IEnumerable<ContactCall> calls)
    {
        ArgumentNullException.ThrowIfNull(calls);
        try
        {
            var latestByContact = await MatchAsync(calls.ToList());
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
            calls.AddRange((await _calls.GetSinceAsync(since)).Select(ContactCall.FromRecord));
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
        IReadOnlyList<SocialContact>? contacts = null;

        foreach (var call in calls)
        {
            IEnumerable<Guid> matches;
            if (PhoneNumberMatcher.GetMatchKey(call.PhoneNumber) is not null)
            {
                matches = numbers.Where(n => PhoneNumberMatcher.AreSame(n.Number, call.PhoneNumber)).Select(n => n.ContactId).Distinct();
            }
            else if (!string.IsNullOrWhiteSpace(call.ContactName))
            {
                contacts ??= await _contacts.GetContactsAsync();
                matches = MatchByName(contacts, call.ContactName);
            }
            else
            {
                continue;
            }

            foreach (var contactId in matches)
            {
                if (!latest.TryGetValue(contactId, out var known) || call.TimestampUtc > known)
                {
                    latest[contactId] = call.TimestampUtc;
                }
            }
        }

        return latest;
    }

    /// <summary>Matches a name only if exactly one contact has it, so namesakes never get each other's calls.</summary>
    private static IEnumerable<Guid> MatchByName(IReadOnlyList<SocialContact> contacts, string name)
    {
        var trimmed = name.Trim();
        var matches = contacts.Where(c => string.Equals(c.DisplayName, trimmed, StringComparison.CurrentCultureIgnoreCase)).Take(2).ToList();
        return matches.Count == 1 ? [matches[0].Id] : [];
    }
}
