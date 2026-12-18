using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Demo;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Default <see cref="ICardService"/> on the <see cref="ICardRepository"/>.
/// </summary>
public sealed class CardService : ICardService
{
    /// <summary>How long "Later" hides a card.</summary>
    public static readonly TimeSpan DefaultParkDuration = TimeSpan.FromHours(3);

    private readonly ICardRepository _repository;
    private readonly ICardAlertCoordinator _alerts;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CardService> _logger;
    private readonly SemaphoreSlim _publishLock = new(1, 1);
    private readonly IDemoModeService? _demo;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardService"/> class.
    /// </summary>
    /// <param name="repository">The stored cards.</param>
    /// <param name="alerts">Announces new cards.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="demo">The demo mode, which shortens "Later" to seconds; without it the real duration always applies.</param>
    public CardService(
        ICardRepository repository,
        ICardAlertCoordinator alerts,
        TimeProvider timeProvider,
        ILogger<CardService> logger,
        IDemoModeService? demo = null)
    {
        _demo = demo;
        _repository = repository;
        _alerts = alerts;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? CardsChanged;

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public Task<ProactiveCard> PublishAsync(ProactiveCard card, CancellationToken cancellationToken = default) =>
        StoreAsync(card, renew: false, cancellationToken);

    /// <inheritdoc />
    public Task<ProactiveCard> RenewAsync(ProactiveCard card, CancellationToken cancellationToken = default) =>
        StoreAsync(card, renew: true, cancellationToken);

    /// <inheritdoc />
    public Task<ProactiveCard?> GetAsync(Guid cardId) => _repository.GetAsync(cardId);

    /// <inheritdoc />
    public Task<ProactiveCard?> FindBySourceKeyAsync(string sourceKey) => _repository.GetBySourceKeyAsync(sourceKey);

    /// <inheritdoc />
    public Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc) => _repository.GetDismissedSinceAsync(fromUtc);

    /// <inheritdoc />
    public Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc) => _repository.GetCompletedSinceAsync(fromUtc);

    /// <inheritdoc />
    public Task<IReadOnlyList<ProactiveCard>> GetVisibleCardsAsync() => _repository.GetVisibleAsync(UtcNow);

    /// <inheritdoc />
    public Task DismissAsync(Guid cardId) => ChangeStatusAsync(cardId, ProactiveCardStatus.Dismissed, parkedUntilUtc: null);

    /// <inheritdoc />
    public Task ParkAsync(Guid cardId, TimeSpan? duration = null)
    {
        var parkFor = duration ?? (_demo?.IsEnabled == true ? DemoModeTimings.CardParkDuration : DefaultParkDuration);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(parkFor, TimeSpan.Zero, nameof(duration));
        return ChangeStatusAsync(cardId, ProactiveCardStatus.Parked, UtcNow + parkFor);
    }

    /// <inheritdoc />
    public async Task<bool> RestoreAsync(Guid cardId)
    {
        var card = await _repository.GetAsync(cardId).ConfigureAwait(false);
        if (card is null)
        {
            _logger.LogWarning("Card {CardId} not found for restore", cardId);
            return false;
        }

        if (card.Status is not (ProactiveCardStatus.Dismissed or ProactiveCardStatus.Parked))
        {
            _logger.LogInformation("Card {CardId} is {Status} and is not restored", cardId, card.Status);
            return false;
        }

        await SaveStatusAsync(card, ProactiveCardStatus.Active, parkedUntilUtc: null).ConfigureAwait(false);
        _logger.LogInformation("Card {CardId} was restored", cardId);
        CardsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <inheritdoc />
    public Task CompleteAsync(Guid cardId) => ChangeStatusAsync(cardId, ProactiveCardStatus.Completed, parkedUntilUtc: null);

    /// <inheritdoc />
    public async Task<int> RetireAsync(ProactiveCardType cardType, IReadOnlyCollection<string> currentSourceKeys)
    {
        ArgumentNullException.ThrowIfNull(currentSourceKeys);
        var stale = (await _repository.GetOpenByTypeAsync(cardType).ConfigureAwait(false))
            .Where(c => c.SourceKey is null || !currentSourceKeys.Contains(c.SourceKey))
            .ToList();
        foreach (var card in stale)
        {
            await SaveStatusAsync(card, ProactiveCardStatus.Completed, parkedUntilUtc: null).ConfigureAwait(false);
        }

        if (stale.Count > 0)
        {
            _logger.LogInformation("Retired {Count} cards of type {CardType}", stale.Count, cardType);
            CardsChanged?.Invoke(this, EventArgs.Empty);
        }

        return stale.Count;
    }

    private async Task<ProactiveCard> StoreAsync(ProactiveCard card, bool renew, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentException.ThrowIfNullOrWhiteSpace(card.Title, nameof(card));

        ProactiveCard stored;
        bool isNew;

        // Serialized, so two producers publishing the same source key never create two cards.
        await _publishLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var existing = await FindExistingAsync(card).ConfigureAwait(false);
            isNew = existing is null;
            stored = existing ?? CreateNew(card);
            CopyContent(card, stored);
            if (renew && stored.Status == ProactiveCardStatus.Completed)
            {
                stored.Status = ProactiveCardStatus.Active;
                stored.ParkedUntilUtc = null;
            }

            stored.UpdatedAtUtc = UtcNow;
            await _repository.SaveAsync(stored).ConfigureAwait(false);
        }
        finally
        {
            _publishLock.Release();
        }

        var action = isNew ? "Published" : renew ? "Renewed" : "Updated";
        _logger.LogInformation("{Action} card {CardId} of type {CardType}", action, stored.Id, stored.CardType);
        CardsChanged?.Invoke(this, EventArgs.Empty);

        // A renewed card is announced again, but only while the user can see it: not after a dismiss or a "Later".
        if (isNew || (renew && stored.IsVisibleAt(UtcNow)))
        {
            await _alerts.AnnounceAsync(stored, cancellationToken).ConfigureAwait(false);
        }

        return stored;
    }

    private async Task<ProactiveCard?> FindExistingAsync(ProactiveCard card)
    {
        if (!string.IsNullOrWhiteSpace(card.SourceKey))
        {
            return await _repository.GetBySourceKeyAsync(card.SourceKey).ConfigureAwait(false);
        }

        return card.Id == Guid.Empty ? null : await _repository.GetAsync(card.Id).ConfigureAwait(false);
    }

    private ProactiveCard CreateNew(ProactiveCard card) => new()
    {
        Id = card.Id == Guid.Empty ? Guid.NewGuid() : card.Id,
        SourceKey = string.IsNullOrWhiteSpace(card.SourceKey) ? null : card.SourceKey,
        CreatedAtUtc = UtcNow,
        Status = ProactiveCardStatus.Active
    };

    private static void CopyContent(ProactiveCard source, ProactiveCard target)
    {
        target.CardType = source.CardType;
        target.Category = source.Category;
        target.Title = source.Title.Trim();
        target.ShortText = CardText.PreTruncate(source.ShortText);
        target.DetailText = string.IsNullOrWhiteSpace(source.DetailText) ? null : source.DetailText.Trim();
        target.AvatarPath = string.IsNullOrWhiteSpace(source.AvatarPath) ? null : source.AvatarPath;
        target.IconGlyph = source.IconGlyph;
        target.Accent = source.Accent;
        target.PrimaryAction = source.PrimaryAction;
        target.PrimaryActionPayload = source.PrimaryActionPayload;
        target.SecondaryActions = source.SecondaryActions;
    }

    private async Task ChangeStatusAsync(Guid cardId, ProactiveCardStatus status, DateTime? parkedUntilUtc)
    {
        var card = await _repository.GetAsync(cardId).ConfigureAwait(false);
        if (card is null)
        {
            _logger.LogWarning("Card {CardId} not found for status {Status}", cardId, status);
            return;
        }

        await SaveStatusAsync(card, status, parkedUntilUtc).ConfigureAwait(false);
        _logger.LogInformation("Card {CardId} is now {Status}", cardId, status);
        CardsChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task SaveStatusAsync(ProactiveCard card, ProactiveCardStatus status, DateTime? parkedUntilUtc)
    {
        card.Status = status;
        card.ParkedUntilUtc = parkedUntilUtc;
        card.UpdatedAtUtc = UtcNow;
        await _repository.SaveAsync(card).ConfigureAwait(false);
        _alerts.Withdraw(card);
    }
}
