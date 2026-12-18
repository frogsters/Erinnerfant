using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Data pool source of the <see cref="CallRecord"/>s. Callers are named after the person in the app, else
/// the matching social contact (while the contact groups are enabled), else the call log.
/// </summary>
public sealed class CallDataPoolSource : IDataPoolSource
{
    private readonly ICallRecordRepository _calls;
    private readonly IPersonRepository _people;
    private readonly IContactRepository _contacts;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CallDataPoolSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallDataPoolSource"/> class.
    /// </summary>
    public CallDataPoolSource(
        ICallRecordRepository calls,
        IPersonRepository people,
        IContactRepository contacts,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        ILogger<CallDataPoolSource> logger)
    {
        _calls = calls;
        _people = people;
        _contacts = contacts;
        _features = features;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public DataPoolSourceKind Kind => DataPoolSourceKind.Call;

    /// <inheritdoc />
    public string? RequiredFeature => FeatureNames.CallLog;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default)
    {
        var zone = _timeProvider.LocalTimeZone;
        var calls = (await _calls.GetBetweenAsync(range.GetStartUtc(zone), range.GetEndUtc(zone)))
            // Very short conversations are dialing mistakes or "I'll call back" and are left out of the diary (issue #153).
            .Where(call => !CallRules.IsShortConversation(call))
            .ToList();
        if (calls.Count == 0)
        {
            return [];
        }

        // Very short conversations are dialing mistakes or "I'll call back" and are left out of the diary (issue #153).
        calls = calls.Where(call => !CallRules.IsShortConversation(call)).ToList();
        if (calls.Count == 0)
        {
            return [];
        }

        var people = (await _people.GetPeopleAsync()).ToDictionary(p => p.Id, p => p.Name);
        var contacts = await LoadContactsAsync(calls);

        return calls
            .Select(call =>
            {
                var personName = call.PersonId is { } personId ? people.GetValueOrDefault(personId) : null;
                var contact = contacts.Find(call);
                return new DataPoolEntry
                {
                    Kind = DataPoolSourceKind.Call,
                    SourceEntityId = call.Id,
                    TimestampUtc = DateTime.SpecifyKind(call.TimestampUtc, DateTimeKind.Utc),
                    LocalTime = DataPoolTime.ToLocal(call.TimestampUtc, zone),
                    Title = CallerNames.Resolve(personName, contact?.DisplayName ?? call.ContactName, call.PhoneNumber),
                    Duration = CallDuration(call),
                    RelatedContactId = contact?.Id,
                    RelatedCallId = call.Id,
                    CallDirection = call.Direction,
                    PhoneNumber = string.IsNullOrWhiteSpace(call.PhoneNumber) ? null : call.PhoneNumber,
                    IsManualCall = call.IsManual,
                    IsExcludedFromScoring = call.IsExcludedFromScoring
                };
            })
            .ToList();
    }

    /// <summary>Loads the contacts of the calls; naming callers is optional, so a failure only costs the names.</summary>
    /// <summary>
    /// Talk time of a call; <see cref="TimeSpan.Zero"/> for an outgoing call that was not answered, <c>null</c> if unknown
    /// (manual calls), so the summary can tell "nicht erreicht" apart (issue #153).
    /// </summary>
    private static TimeSpan? CallDuration(CallRecord call) =>
        call.DurationSeconds > 0 ? TimeSpan.FromSeconds(call.DurationSeconds)
        : !call.IsManual && call.Direction == CallDirection.Outgoing ? TimeSpan.Zero
        : null;

    private async Task<ContactLookup> LoadContactsAsync(IReadOnlyList<CallRecord> calls)
    {
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            return ContactLookup.None;
        }

        try
        {
            var keys = calls.Select(c => PhoneNumberMatcher.GetMatchKey(c.PhoneNumber)).OfType<string>().Distinct().ToList();
            var numbers = await _contacts.FindPhoneNumbersAsync(keys);
            var contacts = await _contacts.GetContactsAsync();
            return new ContactLookup(new ContactMatcher(numbers, contacts), contacts.ToDictionary(c => c.Id));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Matching calls to contacts failed; showing the call log names");
            return ContactLookup.None;
        }
    }

    private sealed record ContactLookup(ContactMatcher Matcher, IReadOnlyDictionary<Guid, SocialContact> Contacts)
    {
        public static ContactLookup None { get; } = new(new ContactMatcher([], []), new Dictionary<Guid, SocialContact>());

        /// <summary>Gets the contact of a call, or <c>null</c> if none or several contacts match.</summary>
        public SocialContact? Find(CallRecord call)
        {
            var matches = Matcher.Match(call.PhoneNumber, call.ContactName);
            return matches.Count == 1 ? Contacts.GetValueOrDefault(matches[0]) : null;
        }
    }
}
