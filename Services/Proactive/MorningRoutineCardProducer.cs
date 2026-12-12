using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Producer of the morning invitation (issue #49): from the chosen wake-up time for a few hours, one calm card per day
/// leads into the review of yesterday and the last week with the recall quiz. In the background it arrives as a gentle
/// notification; completing the routine completes the card.
/// </summary>
public sealed class MorningRoutineCardProducer : IProactiveCardProducer
{
    /// <summary>How long after the wake-up time a new invitation is still delivered.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(4);

    /// <summary>Secondary actions of the morning card.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions = ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly IMorningRoutineStateStore _state;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="MorningRoutineCardProducer"/> class.
    /// </summary>
    public MorningRoutineCardProducer(IMorningRoutineStateStore state, TimeProvider timeProvider)
    {
        _state = state;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public ProactiveCardType CardType => ProactiveCardType.MorningRoutine;

    /// <inheritdoc />
    public ProactiveProducerPriority Priority => ProactiveProducerPriority.MorningRoutine;

    /// <summary>Gets a value indicating whether a new invitation is due at <paramref name="localTime"/>.</summary>
    /// <param name="localTime">The local time of day.</param>
    /// <param name="wakeUp">The chosen wake-up time.</param>
    public static bool IsDue(TimeOnly localTime, TimeOnly wakeUp) =>
        localTime >= wakeUp && localTime.ToTimeSpan() < wakeUp.ToTimeSpan() + Window;

    /// <inheritdoc />
    public Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Settings.MorningRoutine || _state.LastCompletedDay == context.Today)
        {
            return Task.FromResult(ProactiveProduction.Empty);
        }

        // Today's card stays until the end of the day; cards of earlier days are retired.
        var key = MorningRoutineService.CreateSourceKey(context.Today);
        var now = TimeOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        if (!IsDue(now, context.Settings.MorningRoutineTime))
        {
            return Task.FromResult(new ProactiveProduction([], [key]));
        }

        var card = new ProactiveCard
        {
            SourceKey = key,
            CardType = ProactiveCardType.MorningRoutine,
            Title = AppResources.MorningRoutineCardTitle,
            ShortText = AppResources.MorningRoutineCardText,
            DetailText = AppResources.MorningRoutineCardText,
            IconGlyph = Icons.WeatherClear,
            Accent = ProactiveCardAccent.Calm,
            PrimaryAction = ProactiveCardAction.Navigate,
            PrimaryActionPayload = Services.Routes.DiaryMorningRoutine,
            SecondaryActions = SecondaryActions
        };
        return Task.FromResult(new ProactiveProduction([new ProactiveCandidate(card, SubjectId: null)], [key]));
    }
}
