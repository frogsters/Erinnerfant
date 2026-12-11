using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IScoringExclusionRepository"/>.
/// </summary>
public sealed class ScoringExclusionRepository : IScoringExclusionRepository
{
    private const string Flag = nameof(Event.IsExcludedFromScoring);

    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringExclusionRepository"/> class.
    /// </summary>
    public ScoringExclusionRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<bool> SetExcludedAsync(ScoredRecordKind kind, Guid id, bool isExcluded)
    {
        var table = kind switch
        {
            ScoredRecordKind.Event => nameof(Event),
            ScoredRecordKind.Call => nameof(CallRecord),
            ScoredRecordKind.PlaceVisit => nameof(PlaceVisit),
            ScoredRecordKind.DriveTrip => nameof(DriveTrip),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown record kind.")
        };

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var updated = 0;
        await db.RunInTransactionAsync(connection =>
        {
            updated = connection.Execute($"UPDATE {table} SET {Flag} = ? WHERE Id = ?", isExcluded, id);
            if (kind == ScoredRecordKind.PlaceVisit)
            {
                connection.Execute(
                    $"UPDATE {nameof(DriveTrip)} SET {Flag} = ? WHERE Id IN " +
                    $"(SELECT {nameof(PlaceVisit.DriveTripId)} FROM {nameof(PlaceVisit)} WHERE Id = ?)",
                    isExcluded,
                    id);
            }
        }).ConfigureAwait(false);
        return updated > 0;
    }
}
