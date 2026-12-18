using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IHomeWidgetLayoutRepository"/> (issue #149).
/// </summary>
public sealed class HomeWidgetLayoutRepository : IHomeWidgetLayoutRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;
    private readonly TimeProvider _time;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetLayoutRepository"/> class.
    /// </summary>
    public HomeWidgetLayoutRepository(ISqliteConnectionProvider connectionProvider, TimeProvider? time = null)
    {
        _connectionProvider = connectionProvider ?? throw new ArgumentNullException(nameof(connectionProvider));
        _time = time ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public event EventHandler? LayoutChanged;

    /// <inheritdoc />
    public async Task<IReadOnlyList<HomeWidgetInstance>> GetAllAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var rows = await db.Table<HomeWidgetInstance>()
            .OrderBy(w => w.Position)
            .ToListAsync()
            .ConfigureAwait(false);
        return rows;
    }

    /// <inheritdoc />
    public async Task<HomeWidgetInstance?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<HomeWidgetInstance>()
            .Where(w => w.Id == id)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<HomeWidgetInstance?> GetFirstByTypeAsync(string typeKey, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeKey);
        ct.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<HomeWidgetInstance>()
            .Where(w => w.TypeKey == typeKey)
            .OrderBy(w => w.Position)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> HasAnyAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<HomeWidgetInstance>().CountAsync().ConfigureAwait(false) > 0;
    }

    /// <inheritdoc />
    public async Task SaveAsync(HomeWidgetInstance instance, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ct.ThrowIfCancellationRequested();
        if (instance.Id == Guid.Empty)
        {
            instance.Id = Guid.NewGuid();
        }

        instance.UpdatedAtUtc = _time.GetUtcNow().UtcDateTime;
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(instance).ConfigureAwait(false);
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task ReplaceAllAsync(IReadOnlyList<HomeWidgetInstance> instances, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(instances);
        ct.ThrowIfCancellationRequested();
        var now = _time.GetUtcNow().UtcDateTime;
        var normalized = new List<HomeWidgetInstance>(instances.Count);
        for (var i = 0; i < instances.Count; i++)
        {
            var src = instances[i];
            normalized.Add(new HomeWidgetInstance
            {
                Id = src.Id == Guid.Empty ? Guid.NewGuid() : src.Id,
                TypeKey = src.TypeKey,
                Position = i,
                Size = src.Size,
                IsVisible = src.IsVisible,
                ConfigJson = string.IsNullOrWhiteSpace(src.ConfigJson) ? "{}" : src.ConfigJson,
                UpdatedAtUtc = now
            });
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            conn.DeleteAll<HomeWidgetInstance>();
            foreach (var item in normalized)
            {
                conn.Insert(item);
            }
        }).ConfigureAwait(false);

        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var now = _time.GetUtcNow().UtcDateTime;
        await db.RunInTransactionAsync(conn =>
        {
            conn.Delete<HomeWidgetInstance>(id);
            var remaining = conn.Table<HomeWidgetInstance>().OrderBy(w => w.Position).ToList();
            for (var i = 0; i < remaining.Count; i++)
            {
                if (remaining[i].Position != i)
                {
                    remaining[i].Position = i;
                    remaining[i].UpdatedAtUtc = now;
                    conn.Update(remaining[i]);
                }
            }
        }).ConfigureAwait(false);

        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }
}
