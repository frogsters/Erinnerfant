using Erinnerfant.Models;
using Erinnerfant.Services.Cards;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Producer of the daily check-ins (issue #37): at most one gentle card per window (late morning, noon, afternoon, early
/// evening, late evening; as many as the setting allows, issue #53) with a concrete small activity. The worker adds the global budget and the quiet hours; in the background the
/// card arrives as a calm notification with a soft chime on the lock screen.
/// </summary>
/// <remarks>
/// Cooldowns come from the persisted delivery ledger: once per window and day, at most as many a day as chosen and
/// ninety minutes apart. The ledger books every check-in under its slot key. Check-ins of earlier days are retired.
/// The hint to an open list (issue #86) is the exception to the slot keys: it has one card per list and day, so each
/// later check-in renews that card instead of adding another, and it is retired once the list is done or replaced.
/// </remarks>
public sealed class CheckInCardProducer : IProactiveCardProducer
{
    /// <summary>Secondary actions of every check-in card.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly IProactiveEngagementService _engagement;
    private readonly ICardService _cards;
    private readonly ProactiveEngagementOptions _options;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckInCardProducer"/> class.
    /// </summary>
    public CheckInCardProducer(IProactiveEngagementService engagement, ICardService cards, ProactiveEngagementOptions options, TimeProvider timeProvider)
    {
        _engagement = engagement;
        _cards = cards;
        _options = options;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public ProactiveCardType CardType => ProactiveCardType.CheckIn;

    /// <inheritdoc />
    public ProactiveProducerPriority Priority => ProactiveProducerPriority.CheckIns;

    /// <inheritdoc />
    public async Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Settings.DailyCheckIns)
        {
            return ProactiveProduction.Empty;
        }

        var snapshot = await _engagement.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var deliveredToday = context.RecentDeliveries
            .Where(d => d.CardType == ProactiveCardType.CheckIn)
            .Select(d => (Slot: ProactiveEngagementPlanner.ParseCheckInSlot(d.SourceKey, context.Today), d.SourceKey, d.DeliveredAtUtc))
            .Where(d => d.Slot is not null)
            .ToList();
        var currentKeys = await GetCurrentSlotKeysAsync(deliveredToday.Select(d => d.SourceKey!)).ConfigureAwait(false);
        string? openListKey = snapshot.OpenListId is { } openListId ? ProactiveEngagementPlanner.CreateOpenListKey(openListId, context.Today) : null;
        if (openListKey is not null)
        {
            currentKeys.Add(openListKey);
        }

        var slot = ProactiveEngagementPlanner.GetDueSlot(
            _timeProvider.GetLocalNow().DateTime,
            context.NowUtc,
            QuietHours.For(context.Settings.QuietHours),
            deliveredToday.Select(d => (d.Slot!.Value, d.DeliveredAtUtc)).ToList(),
            _options,
            context.Settings.CheckInsPerDay);
        if (slot is null)
        {
            return new ProactiveProduction([], currentKeys);
        }

        var activity = ProactiveEngagementPlanner.ChooseActivity(snapshot, slot.Value, context.Today, context.Settings.CheckInsPerDay);
        var invitation = EngagementTexts.CreateInvitation(activity, snapshot);
        var slotKey = ProactiveEngagementPlanner.CreateCheckInKey(slot.Value, context.Today);
        var pointsToList = activity == EngagementActivity.OpenList && snapshot.OpenListId is not null;
        var card = new ProactiveCard
        {
            SourceKey = pointsToList ? openListKey : slotKey,
            CardType = ProactiveCardType.CheckIn,
            Category = slot.Value.ToString(),
            Title = EngagementTexts.GetCheckInTitle(slot.Value),
            ShortText = CardText.PreTruncate(invitation.Text),
            DetailText = invitation.Text,
            IconGlyph = EngagementTexts.GetGlyph(activity),
            Accent = ProactiveCardAccent.Calm,
            PrimaryAction = pointsToList ? ProactiveCardAction.OpenList
                : invitation.Route is null ? ProactiveCardAction.None : ProactiveCardAction.Navigate,
            PrimaryActionPayload = pointsToList ? snapshot.OpenListId.ToString() : invitation.Route,
            SecondaryActions = SecondaryActions
        };
        if (!pointsToList)
        {
            currentKeys.Add(slotKey);
        }

        // The slot is booked under its own key either way, so the limits and the spacing of the check-ins stay as they were.
        return new ProactiveProduction(
            [new ProactiveCandidate(card, SubjectId: null, RenewsExisting: pointsToList, LedgerKey: slotKey)],
            currentKeys);
    }

    /// <summary>
    /// Gets the slot keys of today's check-ins that still count as current. Cards of earlier versions that hinted at a
    /// list under a slot key are left out, so the worker retires them and the list has a single card from then on.
    /// </summary>
    private async Task<List<string>> GetCurrentSlotKeysAsync(IEnumerable<string> deliveredKeys)
    {
        var current = new List<string>();
        foreach (var key in deliveredKeys)
        {
            var card = await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false);
            if (card is null || !IsEarlierOpenListCard(card))
            {
                current.Add(key);
            }
        }

        return current;
    }

    private static bool IsEarlierOpenListCard(ProactiveCard card) =>
        card.PrimaryAction == ProactiveCardAction.Navigate && card.PrimaryActionPayload == Routes.Lists;
}
