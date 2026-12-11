using Erinnerfant.Models;
using Microsoft.Extensions.Logging;
using SQLite;

namespace Erinnerfant.Data;

/// <summary>
/// Default <see cref="ISqliteConnectionProvider"/> opening one connection for the app's lifetime.
/// </summary>
/// <remarks>
/// Tables are created with <see cref="SQLiteAsyncConnection.CreateTableAsync{T}"/>, which also adds
/// missing columns and indexes to existing tables, so databases of older app versions are upgraded
/// in place without data loss.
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
            await connection.CreateTableAsync<RecallTask>().ConfigureAwait(false);
            await connection.CreateTableAsync<List>().ConfigureAwait(false);
            await connection.CreateTableAsync<ListItem>().ConfigureAwait(false);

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
