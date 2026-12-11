namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one picture puzzle level (issue #27). A level number always stands for exactly these
/// parameters, so scores stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, starting at 1.</param>
/// <param name="GridSize">The number of rows and columns; the photo is cut into <c>GridSize × GridSize</c> pieces.</param>
/// <param name="ShowsHelperGrid">Whether the target outline and correctly placed pieces are shown.</param>
/// <param name="RotatesPieces">Whether pieces are shuffled with quarter turns that have to be turned back.</param>
/// <param name="TimeLimit">The time to finish the round, or <c>null</c> without a limit.</param>
/// <param name="ReferenceTime">The time a confident player needs; faster rounds get the full time share of the score.</param>
public sealed record ImagePuzzleLevel(
    int Level,
    int GridSize,
    bool ShowsHelperGrid,
    bool RotatesPieces,
    TimeSpan? TimeLimit,
    TimeSpan ReferenceTime)
{
    /// <summary>Gets the number of pieces.</summary>
    public int PieceCount => GridSize * GridSize;

    /// <summary>Gets a value indicating whether the round has a time limit.</summary>
    public bool HasTimeLimit => TimeLimit is not null;

    /// <summary>Gets a value indicating whether the level belongs to the optional extension beyond the standard levels.</summary>
    public bool IsExtension => Level > ImagePuzzleLevelCatalog.StandardLevelCount;
}
