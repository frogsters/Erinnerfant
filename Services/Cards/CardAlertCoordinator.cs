using Erinnerfant.Models;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Default <see cref="ICardAlertCoordinator"/> applying <see cref="CardAlertPolicy"/> with the admin's mute setting.
/// </summary>
public sealed class CardAlertCoordinator : ICardAlertCoordinator
{
    private readonly ICardAlertService _alerts;
    private readonly ISettingsService _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CardAlertCoordinator> _logger;
    private readonly IGentleCueService? _gentleCues;
    private readonly object _lock = new();
    private bool _isFeedScrolling;
    private bool _isToneDeferred;
    private DateTimeOffset? _lastToneUtc;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardAlertCoordinator"/> class.
    /// </summary>
    /// <param name="alerts">The platform tone and notification.</param>
    /// <param name="settings">The mute setting.</param>
    /// <param name="timeProvider">The clock of the tone interval.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="gentleCues">The soft chime with gentle vibration of the daily check-ins (issue #37), if available.</param>
    public CardAlertCoordinator(
        ICardAlertService alerts,
        ISettingsService settings,
        TimeProvider timeProvider,
        ILogger<CardAlertCoordinator> logger,
        IGentleCueService? gentleCues = null)
    {
        _gentleCues = gentleCues;
        _alerts = alerts;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsFeedScrolling
    {
        get
        {
            lock (_lock)
            {
                return _isFeedScrolling;
            }
        }
    }

    /// <inheritdoc />
    public async Task AnnounceAsync(ProactiveCard card, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);
        try
        {
            CardAlertKind kind;
            lock (_lock)
            {
                kind = CardAlertPolicy.Decide(_alerts.IsAppInForeground, _isFeedScrolling, _settings.Current.MuteCardTones);
                if (kind == CardAlertKind.DeferredTone)
                {
                    _isToneDeferred = true;
                }
            }

            _logger.LogInformation("Card {CardId} of type {CardType} announced by {AlertKind}", card.Id, card.CardType, kind);
            switch (kind)
            {
                case CardAlertKind.Tone when card.CardType == ProactiveCardType.CheckIn && _gentleCues is not null:
                    // A check-in is an invitation: the soft chime with a gentle vibration instead of the trumpet.
                    await _gentleCues.PlayAsync(withSound: true, cancellationToken).ConfigureAwait(false);
                    break;
                case CardAlertKind.Tone:
                    await PlayToneIfDueAsync(cancellationToken).ConfigureAwait(false);
                    break;
                case CardAlertKind.Notification when CardAlertPolicy.AllowsBackgroundNotification(card.CardType):
                    await _alerts.ShowNotificationAsync(card).ConfigureAwait(false);
                    break;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Announcing card {CardId} failed", card.Id);
        }
    }

    /// <inheritdoc />
    public async Task SetFeedScrollingAsync(bool isScrolling)
    {
        bool playDeferred;
        lock (_lock)
        {
            _isFeedScrolling = isScrolling;
            playDeferred = !isScrolling && _isToneDeferred;
            if (playDeferred)
            {
                _isToneDeferred = false;
            }
        }

        if (!playDeferred)
        {
            return;
        }

        try
        {
            // The situation may have changed while the user scrolled.
            if (CardAlertPolicy.Decide(_alerts.IsAppInForeground, isFeedScrolling: false, _settings.Current.MuteCardTones) == CardAlertKind.Tone)
            {
                await PlayToneIfDueAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Playing the deferred card tone failed");
        }
    }

    /// <inheritdoc />
    public void Withdraw(ProactiveCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        try
        {
            _alerts.CancelNotification(card);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Removing the notification of card {CardId} failed", card.Id);
        }
    }

    private Task PlayToneIfDueAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var now = _timeProvider.GetUtcNow();
            if (!CardAlertPolicy.IsToneDue(_lastToneUtc, now))
            {
                return Task.CompletedTask;
            }

            _lastToneUtc = now;
        }

        return _alerts.PlayToneAsync(cancellationToken);
    }
}
