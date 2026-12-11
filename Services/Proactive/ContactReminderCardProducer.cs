using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// First producer of the periodic worker (issue #22): gentle call reminders of the contact groups (#18), exactly one
/// person per card with the contact photo and a call on tap.
/// </summary>
/// <remarks>
/// A contact called yesterday or today for at least the minimum call duration is left out; calls the admin excluded
/// from scoring do not count. The due contacts are rotated with a random factor, and the source key names the
/// contact and the local day, so a card swiped away stays away for the rest of the day.
/// </remarks>
public sealed class ContactReminderCardProducer : IProactiveCardProducer
{
    /// <summary>Most due contacts read per run; far more than the daily budget, so the rotation has a real choice.</summary>
    public const int MaxDueContacts = 50;

    /// <summary>Secondary actions of every contact reminder card.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly IContactReminderService _reminders;
    private readonly IContactRepository _contacts;
    private readonly IDataPoolService _dataPool;
    private readonly IRandomProvider _random;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactReminderCardProducer"/> class.
    /// </summary>
    public ContactReminderCardProducer(
        IContactReminderService reminders,
        IContactRepository contacts,
        IDataPoolService dataPool,
        IRandomProvider random)
    {
        _reminders = reminders;
        _contacts = contacts;
        _dataPool = dataPool;
        _random = random;
    }

    /// <inheritdoc />
    public ProactiveCardType CardType => ProactiveCardType.ContactReminder;

    /// <inheritdoc />
    public ProactiveProducerPriority Priority => ProactiveProducerPriority.ContactReminders;

    /// <summary>Gets the source key of the reminder card of a contact on a local day.</summary>
    public static string CreateSourceKey(Guid contactId, DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"contact-reminder:{contactId:N}:{day:yyyy-MM-dd}");

    /// <summary>
    /// Gets a value indicating whether a data pool entry is a conversation that counts as contacted: a scorable call with
    /// a known contact that lasted at least <paramref name="minimumSeconds"/>, or was entered manually.
    /// </summary>
    public static bool CountsAsContacted(DataPoolEntry entry, int minimumSeconds)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind == DataPoolSourceKind.Call
            && entry.IsScorable
            && entry.RelatedContactId is not null
            && entry.CallDirection != CallDirection.Missed
            && (entry.IsManualCall || entry.Duration >= TimeSpan.FromSeconds(minimumSeconds));
    }

    /// <inheritdoc />
    public async Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        var due = await _reminders.GetDueRemindersAsync(MaxDueContacts, cancellationToken).ConfigureAwait(false);
        if (due.Count == 0)
        {
            return ProactiveProduction.Empty;
        }

        var contacted = await GetRecentlyContactedAsync(context, cancellationToken).ConfigureAwait(false);
        var eligible = due.Where(r => !contacted.Contains(r.ContactId)).ToList();
        var suggestions = context.RecentDeliveries
            .Where(d => d.CardType == CardType && d.SubjectId is not null)
            .GroupBy(d => d.SubjectId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var candidates = new List<ProactiveCandidate>(eligible.Count);
        foreach (var reminder in ContactReminderRotation.Order(eligible, suggestions, _random))
        {
            var text = ContactReminderRotation.GetText(reminder, suggestions.GetValueOrDefault(reminder.ContactId), eligible.Count);
            var card = await CreateCardAsync(reminder, text, context.Today).ConfigureAwait(false);
            candidates.Add(new ProactiveCandidate(card, reminder.ContactId));
        }

        return new ProactiveProduction(candidates, candidates.Select(c => c.Card.SourceKey!).ToList());
    }

    /// <summary>The contacts called yesterday or today, so they rest on the day after a call.</summary>
    private async Task<HashSet<Guid>> GetRecentlyContactedAsync(ProactiveContext context, CancellationToken cancellationToken)
    {
        var range = new DataPoolRange(context.Today.AddDays(-1), context.Today);
        var calls = await _dataPool.GetEntriesAsync(range, [DataPoolSourceKind.Call], cancellationToken).ConfigureAwait(false);
        return calls.Entries
            .Where(e => CountsAsContacted(e, context.Settings.MinimumCallSeconds))
            .Select(e => e.RelatedContactId!.Value)
            .ToHashSet();
    }

    private async Task<ProactiveCard> CreateCardAsync(ContactReminder reminder, string text, DateOnly day)
    {
        var number = (await _contacts.GetPhoneNumbersAsync(reminder.ContactId).ConfigureAwait(false))
            .Select(p => p.Number)
            .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));

        return new ProactiveCard
        {
            SourceKey = CreateSourceKey(reminder.ContactId, day),
            CardType = ProactiveCardType.ContactReminder,
            Title = reminder.DisplayName,
            ShortText = CardText.PreTruncate(text),
            DetailText = text,
            AvatarPath = reminder.PhotoUri,
            IconGlyph = Icons.Call,
            Accent = ProactiveCardAccent.Primary,
            PrimaryAction = number is null ? ProactiveCardAction.None : ProactiveCardAction.Call,
            PrimaryActionPayload = number,
            SecondaryActions = SecondaryActions
        };
    }
}
