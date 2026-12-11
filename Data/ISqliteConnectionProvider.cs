using SQLite;

namespace Erinnerfant.Data;

/// <summary>
/// Provides the shared, lazily initialized SQLite connection with all tables created.
/// </summary>
public interface ISqliteConnectionProvider
{
    /// <summary>Gets the open connection, creating the database and its tables on first use.</summary>
    Task<SQLiteAsyncConnection> GetConnectionAsync();
}
