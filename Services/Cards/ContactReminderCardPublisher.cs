using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Default <see cref="IContactReminderCardPublisher"/>. The source key names the contact and the local day, so a card
/// swiped away stays away for the rest of the day and a reminder still due returns as a new card the next day.
/// </summary>
public sealed class ContactReminderCardPublisher : IContactReminderCardPublisher
{
    /// <summary>
    /// Most reminder cards shown at once; one suggestion at a time keeps the diary calm until the periodic worker
    /// (#22) brings its own budget and rotation.
    /// </summary>
    public const int MaxCards = 1;

    /// <summary>Secondary actions of every contact reminder card.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly IContactReminderService _reminders;
    private readonly IContactRepository _contacts;
    private readonly ICardService _cards;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactReminderCardPublisher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactReminderCardPublisher"/> class.
    /// </summary>
    public ContactReminderCardPublisher(
        IContactReminderService reminders,
        IContactRepository contacts,
        ICardService cards,
        TimeProvider timeProvider,
        ILogger<ContactReminderCardPublisher> logger)
    {
        _reminders = reminders;
        _contacts = contacts;
        _cards = cards;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Gets the source key of the reminder card of a contact on a local day.</summary>
    public static string CreateSourceKey(Guid contactId, DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"contact-reminder:{contactId:N}:{day:yyyy-MM-dd}");

    /// <inheritdoc />
    public async Task PublishDueAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var reminders = await _reminders.GetDueRemindersAsync(MaxCards, cancellationToken).ConfigureAwait(false);
            var keys = new List<string>(reminders.Count);
            foreach (var reminder in reminders)
            {
                var card = await CreateCardAsync(reminder, today).ConfigureAwait(false);
                keys.Add(card.SourceKey!);
                await _cards.PublishAsync(card, cancellationToken).ConfigureAwait(false);
            }

            await _cards.RetireAsync(ProactiveCardType.ContactReminder, keys).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Publishing the contact reminder cards failed");
        }
    }

    private async Task<ProactiveCard> CreateCardAsync(ContactReminder reminder, DateOnly day)
    {
        var number = (await _contacts.GetPhoneNumbersAsync(reminder.ContactId).ConfigureAwait(false))
            .Select(p => p.Number)
            .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));

        return new ProactiveCard
        {
            SourceKey = CreateSourceKey(reminder.ContactId, day),
            CardType = ProactiveCardType.ContactReminder,
            Title = reminder.DisplayName,
            ShortText = reminder.Text,
            DetailText = reminder.Text,
            AvatarPath = reminder.PhotoUri,
            IconGlyph = Icons.Call,
            Accent = ProactiveCardAccent.Primary,
            PrimaryAction = number is null ? ProactiveCardAction.None : ProactiveCardAction.Call,
            PrimaryActionPayload = number,
            SecondaryActions = SecondaryActions
        };
    }
}
