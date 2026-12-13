using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Producer of the mood hint (issue #90): while the elephant is sad or grumpy, one task card per day says so and nudges
/// the senior to do something, naming the weakest available activity and leading straight to it. The card is retired as
/// soon as the elephant is happy again, and with the day. The worker adds the global budget, the quiet hours and the
/// rest after a dismiss.
/// </summary>
/// <remarks>
/// The day's card keeps its key once it was published, so a later run neither adds nor renews it: at most one mood hint
/// per day, even if the elephant turns happy and sad again. The text variant rotates per category and is remembered, so
/// consecutive hints of a category differ.
/// </remarks>
public sealed class MoodHintCardProducer : IProactiveCardProducer
{
    /// <summary>Prefix of the source key of the mood hint.</summary>
    public const string KeyPrefix = "mood:";

    /// <summary>Secondary actions of the mood hint.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly ITamagotchiService _tamagotchi;
    private readonly ICardService _cards;
    private readonly IScoreRepository _scores;
    private readonly IMoodHintStateStore _state;

    /// <summary>
    /// Initializes a new instance of the <see cref="MoodHintCardProducer"/> class.
    /// </summary>
    public MoodHintCardProducer(ITamagotchiService tamagotchi, ICardService cards, IScoreRepository scores, IMoodHintStateStore state)
    {
        _tamagotchi = tamagotchi;
        _cards = cards;
        _scores = scores;
        _state = state;
    }

    /// <inheritdoc />
    public ProactiveCardType CardType => ProactiveCardType.MoodHint;

    /// <inheritdoc />
    public ProactiveProducerPriority Priority => ProactiveProducerPriority.MoodHint;

    /// <summary>Gets the source key of the mood hint of <paramref name="day"/>.</summary>
    public static string CreateKey(DateOnly day) => KeyPrefix + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets the available activity with the lowest fill, or <c>null</c> if none is available. Ties keep the order of
    /// <see cref="TamagotchiCategory"/>.
    /// </summary>
    public static TamagotchiCategoryStatus? FindWeakest(TamagotchiStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return status.Categories.Where(c => c.IsAvailable).OrderBy(c => c.Fill).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        await CommitDeliveredVariantsAsync(context.Today).ConfigureAwait(false);
        var status = await _tamagotchi.GetStatusAsync(cancellationToken).ConfigureAwait(false);
        var weakest = status.Mood == TamagotchiMood.Happy ? null : FindWeakest(status);
        if (weakest is null)
        {
            return ProactiveProduction.Empty;
        }

        var key = CreateKey(context.Today);
        if (await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false) is { } delivered)
        {
            // Already delivered today: keep it as it is, and remember its text as the last used one.
            if (Enum.TryParse<TamagotchiCategory>(delivered.Category, out var deliveredCategory))
            {
                _state.CommitPreparedVariant(deliveredCategory, context.Today);
            }

            return new ProactiveProduction([], [key]);
        }

        var (gameName, gameRoute) = weakest.Category == TamagotchiCategory.Games
            ? await ChooseGameAsync().ConfigureAwait(false)
            : (null, null);
        var count = MoodHintTexts.CountVariants(status.Mood, weakest.Category);
        var variant = _state.GetPreparedVariant(weakest.Category, context.Today)
            ?? MoodHintTexts.NextVariant(_state.GetLastVariant(weakest.Category), count);
        _state.SetPreparedVariant(weakest.Category, context.Today, variant);
        var text = MoodHintTexts.GetText(status.Mood, weakest.Category, variant, gameName);
        var (action, payload) = GetTarget(weakest.Category, gameRoute);

        var card = new ProactiveCard
        {
            SourceKey = key,
            CardType = ProactiveCardType.MoodHint,
            Category = weakest.Category.ToString(),
            Title = MoodHintTexts.GetTitle(status.Mood),
            ShortText = CardText.PreTruncate(text),
            DetailText = text,
            IconGlyph = MoodHintTexts.GetGlyph(weakest.Category),
            Accent = ProactiveCardAccent.Primary,
            PrimaryAction = action,
            PrimaryActionPayload = payload,
            SecondaryActions = SecondaryActions
        };
        return new ProactiveProduction([new ProactiveCandidate(card, SubjectId: null)], [key]);
    }

    /// <summary>
    /// Remembers the variant of an earlier day's card once it was delivered. The card of a day is only looked up again
    /// on that day, so the commit happens on the next run of a later day.
    /// </summary>
    private async Task CommitDeliveredVariantsAsync(DateOnly today)
    {
        foreach (var category in Enum.GetValues<TamagotchiCategory>())
        {
            if (_state.GetPreparedDay(category) is { } day
                && day < today
                && await _cards.FindBySourceKeyAsync(CreateKey(day)).ConfigureAwait(false) is not null)
            {
                _state.CommitPreparedVariant(category, day);
            }
        }
    }

    /// <summary>Gets the action and payload that lead straight to the activity.</summary>
    private static (ProactiveCardAction Action, string Payload) GetTarget(TamagotchiCategory category, string? gameRoute) => category switch
    {
        TamagotchiCategory.Games => (ProactiveCardAction.OpenPage, gameRoute ?? Routes.Games),
        TamagotchiCategory.Calls => (ProactiveCardAction.OpenPage, Routes.Contacts),
        TamagotchiCategory.Places => (ProactiveCardAction.Navigate, Routes.PlacesOverview),
        _ => (ProactiveCardAction.Navigate, Routes.LogEvent)
    };

    /// <summary>Picks the playable game that was played least recently (never played first) and returns its name and page.</summary>
    private async Task<(string Name, string Route)> ChooseGameAsync()
    {
        QuizType chosen = QuizCatalog.All[0].QuizType;
        var chosenAt = DateTime.MaxValue;
        foreach (var definition in QuizCatalog.All)
        {
            var latest = await _scores.GetLatestScoresAsync(definition.QuizType, 1).ConfigureAwait(false);
            var playedAt = latest.Count == 0 ? DateTime.MinValue : latest[0].RecordedAtUtc;
            if (playedAt < chosenAt)
            {
                chosen = definition.QuizType;
                chosenAt = playedAt;
            }
        }

        return (QuizNames.GetTitle(chosen), QuizRoutes.GetRoute(chosen));
    }

}
