using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;
using SQLite;

namespace Erinnerfant.Data;

/// <summary>
/// Default <see cref="ISqliteConnectionProvider"/> opening one connection for the app's lifetime.
/// </summary>
/// <remarks>
/// Tables are created with <see cref="SQLiteAsyncConnection.CreateTableAsync{T}"/>, which also adds
/// missing columns and indexes to existing tables, so databases of older app versions are upgraded
/// in place without data loss. Tables of removed features, such as the <c>RecallTask</c> table of the spaced
/// recall up to version 1.4, are no longer created or read but never dropped.
/// </remarks>
public sealed class SqliteConnectionProvider : ISqliteConnectionProvider, IAsyncDisposable
{
    private readonly DatabaseOptions _options;
    private readonly ILogger<SqliteConnectionProvider> _logger;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteConnectionProvider"/> class.
    /// </summary>
    public SqliteConnectionProvider(DatabaseOptions options, ILogger<SqliteConnectionProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var connection = new SQLiteAsyncConnection(_options.DatabasePath);

            await connection.CreateTableAsync<Person>().ConfigureAwait(false);
            await connection.CreateTableAsync<Event>().ConfigureAwait(false);
            await connection.CreateTableAsync<Appointment>().ConfigureAwait(false);
            await connection.CreateTableAsync<List>().ConfigureAwait(false);
            await connection.CreateTableAsync<ListItem>().ConfigureAwait(false);
            await connection.CreateTableAsync<FeaturePackage>().ConfigureAwait(false);
            await connection.CreateTableAsync<FeatureFlag>().ConfigureAwait(false);
            await connection.CreateTableAsync<CallRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<Place>().ConfigureAwait(false);
            await connection.CreateTableAsync<LocationCluster>().ConfigureAwait(false);
            await connection.CreateTableAsync<PlaceVisit>().ConfigureAwait(false);
            await connection.CreateTableAsync<LocationSample>().ConfigureAwait(false);
            await connection.CreateTableAsync<DriveTrip>().ConfigureAwait(false);
            await connection.CreateTableAsync<PlaceTrackingSettings>().ConfigureAwait(false);
            await connection.CreateTableAsync<SocialContact>().ConfigureAwait(false);
            await connection.CreateTableAsync<ContactPhoneNumber>().ConfigureAwait(false);
            await connection.CreateTableAsync<EmergencyAlertRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<EmergencySettings>().ConfigureAwait(false);
            await connection.CreateTableAsync<ProactiveCard>().ConfigureAwait(false);
            await connection.CreateTableAsync<ProactiveDelivery>().ConfigureAwait(false);
            await connection.CreateTableAsync<ScoreEntry>().ConfigureAwait(false);
            await connection.CreateTableAsync<GameAbortEntry>().ConfigureAwait(false);
            await connection.CreateTableAsync<QuizHighScore>().ConfigureAwait(false);
            await connection.CreateTableAsync<GameSession>().ConfigureAwait(false);
            await connection.CreateTableAsync<QuizControl>().ConfigureAwait(false);
            await connection.CreateTableAsync<ProfileAnswerRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<DiceQuizRoundRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<DrawingRoundRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<Models.Photos.PhotoThumbnail>().ConfigureAwait(false);
            await connection.CreateTableAsync<Alarm>().ConfigureAwait(false);
            await connection.CreateTableAsync<PhotoGallery>().ConfigureAwait(false);
            await connection.CreateTableAsync<GalleryPhoto>().ConfigureAwait(false);
            await connection.CreateTableAsync<GalleryPhotoTag>().ConfigureAwait(false);
            await connection.CreateTableAsync<PhotoViewRecord>().ConfigureAwait(false);
            await connection.CreateTableAsync<KnowledgeEntry>().ConfigureAwait(false);
            await connection.CreateTableAsync<PhonebookCacheEntry>().ConfigureAwait(false);
            await connection.CreateTableAsync<PhonebookCacheState>().ConfigureAwait(false);
            await connection.CreateTableAsync<HomeWidgetInstance>().ConfigureAwait(false);
            await BackfillPersonRolesAsync(connection).ConfigureAwait(false);
            await BackfillScoringExclusionAsync(connection).ConfigureAwait(false);
            await BackfillManualLevelAsync(connection).ConfigureAwait(false);

            _logger.LogInformation("Database initialized at {Path}", _options.DatabasePath);
            _connection = connection;
            return connection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize database");
            throw;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <summary>
    /// Assigns <see cref="PersonRole.User"/> to people stored before roles existed; the column added by
    /// the table migration is <c>NULL</c> for them.
    /// </summary>
    private async Task BackfillPersonRolesAsync(SQLiteAsyncConnection connection)
    {
        var migrated = await connection
            .ExecuteAsync($"UPDATE {nameof(Person)} SET {nameof(Person.Role)} = ? WHERE {nameof(Person.Role)} IS NULL", (int)PersonRole.User)
            .ConfigureAwait(false);
        if (migrated > 0)
        {
            _logger.LogInformation("Assigned the default role to {Count} existing people", migrated);
        }
    }

    /// <summary>
    /// Includes the records stored before the soft-exclude flag existed in scoring; the column added by the table
    /// migration is <c>NULL</c> for them, which plain SQL comparisons would treat as neither included nor excluded.
    /// </summary>
    private async Task BackfillScoringExclusionAsync(SQLiteAsyncConnection connection)
    {
        foreach (var table in new[] { nameof(Event), nameof(CallRecord), nameof(PlaceVisit), nameof(DriveTrip) })
        {
            var migrated = await connection
                .ExecuteAsync($"UPDATE {table} SET {nameof(Event.IsExcludedFromScoring)} = 0 WHERE {nameof(Event.IsExcludedFromScoring)} IS NULL")
                .ConfigureAwait(false);
            if (migrated > 0)
            {
                _logger.LogInformation("Included {Count} existing {Table} records in scoring", migrated, table);
            }
        }
    }

    /// <summary>
    /// Marks the scores stored before issue #57 as played on the recommended level; the flag column added by the table
    /// migration is <c>NULL</c> for them. Their recommended level and relative values stay <c>NULL</c>, i.e. unknown.
    /// </summary>
    private async Task BackfillManualLevelAsync(SQLiteAsyncConnection connection)
    {
        var migrated = await connection
            .ExecuteAsync($"UPDATE {nameof(ScoreEntry)} SET {nameof(ScoreEntry.IsManualLevel)} = 0 WHERE {nameof(ScoreEntry.IsManualLevel)} IS NULL")
            .ConfigureAwait(false);
        if (migrated > 0)
        {
            _logger.LogInformation("Marked {Count} existing scores as played on the recommended level", migrated);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }

        _initLock.Dispose();
    }
}
