using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallbackSuggestionService"/> (issue #153).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>An unanswered outgoing call leads to "Willst du Elisabeth nochmal anrufen?", a missed incoming call to
/// "Elisabeth hat angerufen, magst du zurückrufen?". A tap calls the number.</item>
/// <item>The source key names the person and the triggering call, so a card the user put away stays away, while a new
/// missed call of the same person brings a new card.</item>
/// <item>Cards that are no longer suggested, e.g. because a conversation followed or the call is older than
/// <see cref="CallbackPlanner.SuggestionWindow"/>, are completed.</item>
/// <item>Calls without a number get no card, because there is nothing to call.</item>
/// </list>
/// </remarks>
public sealed class CallbackSuggestionService : ICallbackSuggestionService
{
    /// <summary>Prefix of the source keys of callback cards.</summary>
    public const string SourceKeyPrefix = "callback:";

    private readonly ICallRecordRepository _calls;
    private readonly IPersonRepository _people;
    private readonly ICardService _cards;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CallbackSuggestionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackSuggestionService"/> class.
    /// </summary>
    public CallbackSuggestionService(
        ICallRecordRepository calls,
        IPersonRepository people,
        ICardService cards,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        ILogger<CallbackSuggestionService> logger)
    {
        _calls = calls;
        _people = people;
        _cards = cards;
        _features = features;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Gets the source key of the callback card of a suggestion.</summary>
    public static string CreateSourceKey(CallbackSuggestion suggestion) =>
        string.Create(CultureInfo.InvariantCulture, $"{SourceKeyPrefix}{suggestion.PersonKey}:{suggestion.Trigger.Id:N}");

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _features.InitializeAsync(cancellationToken).ConfigureAwait(false);
            if (!_features.IsEnabled(FeatureNames.CallLog))
            {
                await _cards.RetireAsync(ProactiveCardType.Callback, []).ConfigureAwait(false);
                return;
            }

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var calls = await _calls.GetSinceAsync(nowUtc - CallbackPlanner.SuggestionWindow).ConfigureAwait(false);
            var suggestions = CallbackPlanner.Plan(calls, nowUtc)
                .Where(s => !string.IsNullOrWhiteSpace(s.Trigger.PhoneNumber))
                .ToList();
            var people = suggestions.Count > 0 ? await _people.GetPeopleAsync().ConfigureAwait(false) : [];

            // Retire first, so an older card of the same person is gone before the new one appears.
            var keys = suggestions.Select(CreateSourceKey).ToList();
            await _cards.RetireAsync(ProactiveCardType.Callback, keys).ConfigureAwait(false);

            foreach (var suggestion in suggestions)
            {
                var key = CreateSourceKey(suggestion);
                if (await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false) is not null)
                {
                    continue;
                }

                var trigger = suggestion.Trigger;
                var personName = trigger.PersonId is { } id ? people.FirstOrDefault(p => p.Id == id)?.Name : null;
                var name = CallerNames.Resolve(personName, trigger.ContactName, trigger.PhoneNumber);
                await _cards.PublishAsync(CreateCard(key, suggestion.Reason, name, trigger.PhoneNumber!), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Refreshing the callback suggestions failed");
        }
    }

    /// <summary>Builds the callback card.</summary>
    public static ProactiveCard CreateCard(string sourceKey, CallbackReason reason, string name, string phoneNumber)
    {
        var title = reason == CallbackReason.OutgoingUnanswered
            ? AppResources.CallbackCardRedialTitleFormat
            : AppResources.CallbackCardMissedTitleFormat;
        return new ProactiveCard
        {
            SourceKey = sourceKey,
            CardType = ProactiveCardType.Callback,
            Title = string.Format(CultureInfo.CurrentCulture, title, name),
            ShortText = AppResources.CallbackCardText,
            IconGlyph = Icons.Call,
            Accent = ProactiveCardAccent.Primary,
            PrimaryAction = ProactiveCardAction.Call,
            PrimaryActionPayload = phoneNumber,
            SecondaryActions = ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss
        };
    }
}
