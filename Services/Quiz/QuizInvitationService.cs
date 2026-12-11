using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IQuizInvitationService"/>: counts the main user's finished rounds of the local day.
/// </summary>
public sealed class QuizInvitationService : IQuizInvitationService
{
    /// <summary>The rounds of the daily sequence, about 10–15 minutes of playing.</summary>
    public const int DailyRounds = 5;

    /// <summary>The local hour from which the invitation is offered, so it never greets the morning routine.</summary>
    public const int FirstHour = 9;

    /// <summary>Only "Später" is offered: the card is never swiped or dismissed away.</summary>
    public const ProactiveCardSecondaryActions SecondaryActions = ProactiveCardSecondaryActions.Later;

    private readonly ICardService _cards;
    private readonly IScoreRepository _scores;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuizInvitationService"/> class.
    /// </summary>
    public QuizInvitationService(ICardService cards, IScoreRepository scores, IFeatureFlagService features, TimeProvider timeProvider)
    {
        _cards = cards;
        _scores = scores;
        _features = features;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets the source key of the invitation card of a local day.</summary>
    public static string CreateSourceKey(DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"quiz-invitation:{day:yyyy-MM-dd}");

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!_features.IsEnabled(FeatureNames.Games))
        {
            await _cards.RetireAsync(ProactiveCardType.QuizInvitation, []).ConfigureAwait(false);
            return;
        }

        var now = _timeProvider.GetUtcNow();
        var local = TimeZoneInfo.ConvertTime(now, _timeProvider.LocalTimeZone);
        var today = DateOnly.FromDateTime(local.DateTime);
        var key = CreateSourceKey(today);
        await _cards.RetireAsync(ProactiveCardType.QuizInvitation, [key]).ConfigureAwait(false);

        var midnightUtc = TimeZoneInfo.ConvertTimeToUtc(today.ToDateTime(TimeOnly.MinValue), _timeProvider.LocalTimeZone);
        var done = (await _scores.GetScoresAsync(midnightUtc).ConfigureAwait(false))
            .Count(s => s.SourceType == ScoreSourceType.Quiz && s.IsCompleted);
        var existing = await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false);
        if (done >= DailyRounds)
        {
            if (existing is { Status: not ProactiveCardStatus.Completed })
            {
                await _cards.CompleteAsync(existing.Id).ConfigureAwait(false);
            }

            return;
        }

        if (existing is null && local.Hour < FirstHour)
        {
            return;
        }

        if (existing is { Status: ProactiveCardStatus.Completed or ProactiveCardStatus.Dismissed })
        {
            return;
        }

        var progress = string.Format(CultureInfo.CurrentCulture, AppResources.QuizInvitationProgressFormat, done, DailyRounds);
        if (existing?.ShortText == progress)
        {
            return;
        }

        await _cards.PublishAsync(
            new ProactiveCard
            {
                SourceKey = key,
                CardType = ProactiveCardType.QuizInvitation,
                Title = AppResources.QuizInvitationTitle,
                ShortText = progress,
                DetailText = AppResources.QuizInvitationDetail,
                IconGlyph = Icons.Quiz,
                Accent = ProactiveCardAccent.Primary,
                PrimaryAction = ProactiveCardAction.Navigate,
                PrimaryActionPayload = Routes.Games,
                SecondaryActions = SecondaryActions
            },
            cancellationToken).ConfigureAwait(false);
    }
}
