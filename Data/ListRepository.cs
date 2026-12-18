using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IListRepository"/>.
/// </summary>
public sealed class ListRepository : IListRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListRepository"/> class.
    /// </summary>
    public ListRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<List>> GetListsAsync(bool isActive)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<List>()
            .Where(l => l.IsActive == isActive)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<List?> GetListAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<List>().Where(l => l.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveListAsync(List list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(list).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, ListItemCounts>> GetItemCountsAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var rows = await db.QueryAsync<ItemCountRow>(
                "SELECT ListId, COUNT(*) AS Total, SUM(IsChecked) AS CheckedCount FROM ListItem GROUP BY ListId")
            .ConfigureAwait(false);
        return rows.ToDictionary(r => r.ListId, r => new ListItemCounts(r.Total, r.CheckedCount));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ListItem>> GetItemsAsync(Guid listId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ListItem>()
            .Where(i => i.ListId == listId)
            .OrderBy(i => i.SortOrder)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ListItem?> GetItemAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ListItem>().Where(i => i.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddItemAsync(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            item.SortOrder = connection.ExecuteScalar<int>(
                "SELECT COALESCE(MAX(SortOrder) + 1, 0) FROM ListItem WHERE ListId = ?",
                item.ListId);
            connection.Insert(item);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task UpdateItemAsync(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var updated = await db.UpdateAsync(item).ConfigureAwait(false);
        if (updated == 0)
        {
            throw new InvalidOperationException($"List item {item.Id} does not exist.");
        }
    }

    /// <inheritdoc />
    public async Task DeleteItemAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<ListItem>(id).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RestoreItemAsync(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(item).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ListItemTextUsage>> GetItemTextUsageAsync()
    {
        const string sql = """
            SELECT TRIM(i.Text) AS Text,
                   l.Type AS ListType,
                   COUNT(*) AS UseCount,
                   MAX(COALESCE(i.CheckedAt, l.CreatedAt)) AS LastUsedAt
            FROM ListItem i
            INNER JOIN "List" l ON l.Id = i.ListId
            WHERE TRIM(i.Text) <> ''
            GROUP BY TRIM(i.Text), l.Type
            """;

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var rows = await db.QueryAsync<TextUsageRow>(sql).ConfigureAwait(false);
        return rows
            .Select(r => new ListItemTextUsage(r.Text, r.ListType, r.UseCount, DateTime.SpecifyKind(r.LastUsedAt, DateTimeKind.Utc)))
            .ToArray();
    }

    private sealed class ItemCountRow
    {
        public Guid ListId { get; set; }

        public int Total { get; set; }

        public int CheckedCount { get; set; }
    }

    private sealed class TextUsageRow
    {
        public string Text { get; set; } = string.Empty;

        public ListType ListType { get; set; }

        public int UseCount { get; set; }

        public DateTime LastUsedAt { get; set; }
    }
}
