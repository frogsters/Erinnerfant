using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="ICardRepository"/>.
/// </summary>
public sealed class CardRepository : ICardRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardRepository"/> class.
    /// </summary>
    public CardRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task SaveAsync(ProactiveCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(card).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ProactiveCard?> GetAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveCard>().Where(c => c.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ProactiveCard?> GetBySourceKeyAsync(string sourceKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveCard>().Where(c => c.SourceKey == sourceKey).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProactiveCard>> GetVisibleAsync(DateTime nowUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var open = await db.Table<ProactiveCard>()
            .Where(c => c.Status == ProactiveCardStatus.Active || c.Status == ProactiveCardStatus.Parked)
            .ToListAsync()
            .ConfigureAwait(false);

        // Ids break ties of cards published in the same tick, so the order stays stable between loads.
        return open
            .Where(c => c.IsVisibleAt(nowUtc))
            .OrderBy(c => c.CreatedAtUtc)
            .ThenBy(c => c.Id)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProactiveCard>> GetOpenByTypeAsync(ProactiveCardType cardType)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveCard>()
            .Where(c => c.CardType == cardType && (c.Status == ProactiveCardStatus.Active || c.Status == ProactiveCardStatus.Parked))
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveCard>()
            .Where(c => c.Status == ProactiveCardStatus.Dismissed && c.UpdatedAtUtc >= fromUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveCard>()
            .Where(c => c.Status == ProactiveCardStatus.Completed && c.UpdatedAtUtc >= fromUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
