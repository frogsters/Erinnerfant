using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IQuizControlRepository"/>.
/// </summary>
public sealed class QuizControlRepository : IQuizControlRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuizControlRepository"/> class.
    /// </summary>
    public QuizControlRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<QuizControl> GetAsync(QuizType quizType)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var stored = await db.Table<QuizControl>().Where(c => c.QuizType == quizType).FirstOrDefaultAsync().ConfigureAwait(false);
        return stored ?? new QuizControl { QuizType = quizType };
    }

    /// <inheritdoc />
    public async Task SaveAsync(QuizControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(control).ConfigureAwait(false);
    }
}
