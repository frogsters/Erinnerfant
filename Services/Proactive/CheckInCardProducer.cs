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
/// ninety minutes apart. Check-ins of earlier days are retired.
/// </remarks>
public sealed class CheckInCardProducer : IProactiveCardProducer
{
    /// <summary>Secondary actions of every check-in card.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly IProactiveEngagementService _engagement;
    private readonly ProactiveEngagementOptions _options;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckInCardProducer"/> class.
    /// </summary>
    public CheckInCardProducer(IProactiveEngagementService engagement, ProactiveEngagementOptions options, TimeProvider timeProvider)
    {
        _engagement = engagement;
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

        var deliveredToday = context.RecentDeliveries
            .Where(d => d.CardType == ProactiveCardType.CheckIn)
            .Select(d => (Slot: ProactiveEngagementPlanner.ParseCheckInSlot(d.SourceKey, context.Today), d.SourceKey, d.DeliveredAtUtc))
            .Where(d => d.Slot is not null)
            .ToList();
        var currentKeys = deliveredToday.Select(d => d.SourceKey!).ToList();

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

        var snapshot = await _engagement.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var activity = ProactiveEngagementPlanner.ChooseActivity(snapshot, slot.Value, context.Today, context.Settings.CheckInsPerDay);
        var invitation = EngagementTexts.CreateInvitation(activity, snapshot);
        var key = ProactiveEngagementPlanner.CreateCheckInKey(slot.Value, context.Today);
        var card = new ProactiveCard
        {
            SourceKey = key,
            CardType = ProactiveCardType.CheckIn,
            Category = slot.Value.ToString(),
            Title = EngagementTexts.GetCheckInTitle(slot.Value),
            ShortText = CardText.PreTruncate(invitation.Text),
            DetailText = invitation.Text,
            IconGlyph = EngagementTexts.GetGlyph(activity),
            Accent = ProactiveCardAccent.Calm,
            PrimaryAction = invitation.Route is null ? ProactiveCardAction.None : ProactiveCardAction.Navigate,
            PrimaryActionPayload = invitation.Route,
            SecondaryActions = SecondaryActions
        };
        currentKeys.Add(key);
        return new ProactiveProduction([new ProactiveCandidate(card, SubjectId: null)], currentKeys);
    }
}
