using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IPlaceTrackingSettingsStore"/> keeping a single row.
/// </summary>
public sealed class PlaceTrackingSettingsStore : IPlaceTrackingSettingsStore
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceTrackingSettingsStore"/> class.
    /// </summary>
    public PlaceTrackingSettingsStore(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<PlaceTrackingSettings> GetAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var settings = await db.Table<PlaceTrackingSettings>()
            .Where(s => s.Id == PlaceTrackingSettings.SingletonId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
        return settings ?? new PlaceTrackingSettings();
    }

    /// <inheritdoc />
    public async Task<PlaceTrackingSettings> UpdateAsync(Action<PlaceTrackingSettings> update)
    {
        ArgumentNullException.ThrowIfNull(update);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        PlaceTrackingSettings? settings = null;
        await db.RunInTransactionAsync(connection =>
        {
            settings = connection.Find<PlaceTrackingSettings>(PlaceTrackingSettings.SingletonId) ?? new PlaceTrackingSettings();
            update(settings);
            settings.Id = PlaceTrackingSettings.SingletonId;
            connection.InsertOrReplace(settings);
        }).ConfigureAwait(false);
        return settings!;
    }
}
