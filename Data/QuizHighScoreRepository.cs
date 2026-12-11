using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IQuizHighScoreRepository"/>.
/// </summary>
public sealed class QuizHighScoreRepository : IQuizHighScoreRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuizHighScoreRepository"/> class.
    /// </summary>
    public QuizHighScoreRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<QuizHighScore?> GetAsync(QuizType quizType)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<QuizHighScore>().Where(h => h.QuizType == quizType).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(QuizHighScore highScore)
    {
        ArgumentNullException.ThrowIfNull(highScore);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(highScore).ConfigureAwait(false);
    }
}
