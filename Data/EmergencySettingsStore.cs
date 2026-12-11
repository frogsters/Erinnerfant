using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IEmergencySettingsStore"/> keeping a single row.
/// </summary>
public sealed class EmergencySettingsStore : IEmergencySettingsStore
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencySettingsStore"/> class.
    /// </summary>
    public EmergencySettingsStore(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<EmergencySettings> GetAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var settings = await db.Table<EmergencySettings>()
            .Where(s => s.Id == EmergencySettings.SingletonId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
        return settings ?? new EmergencySettings();
    }

    /// <inheritdoc />
    public async Task SaveAsync(EmergencySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Id = EmergencySettings.SingletonId;
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(settings).ConfigureAwait(false);
    }
}
