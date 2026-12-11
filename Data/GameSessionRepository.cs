using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IGameSessionRepository"/>.
/// </summary>
public sealed class GameSessionRepository : IGameSessionRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameSessionRepository"/> class.
    /// </summary>
    public GameSessionRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<GameSession?> GetAsync(QuizType quizType)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<GameSession>()
            .Where(s => s.QuizType == quizType)
            .OrderByDescending(s => s.UpdatedAtUtc)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<GameSession?> GetLatestAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<GameSession>()
            .OrderByDescending(s => s.UpdatedAtUtc)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            // Only one game per quiz type is kept: starting a new one replaces the old one.
            connection.Execute(
                $"DELETE FROM {nameof(GameSession)} WHERE {nameof(GameSession.QuizType)} = ? AND {nameof(GameSession.Id)} <> ?",
                session.QuizType,
                session.Id);
            connection.InsertOrReplace(session);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<GameSession>(id).ConfigureAwait(false);
    }
}
