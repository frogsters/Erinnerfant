namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Finde Hugo" level (issue #28). A level number always stands for exactly these
/// parameters, so scores stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, starting at 1.</param>
/// <param name="Columns">The number of card columns.</param>
/// <param name="Rows">The number of card rows; never fewer than the columns, so the board fits a portrait screen.</param>
/// <param name="TargetCopies">How many cards show the person to find.</param>
/// <param name="PreviewTime">
/// How long the cards stay face up before they turn by themselves, or <c>null</c> when the player turns them by hand.
/// </param>
/// <param name="ReferenceTime">The search time a confident player needs; faster searches get the full time share of the score.</param>
public sealed record FindHugoLevel(
    int Level,
    int Columns,
    int Rows,
    int TargetCopies,
    TimeSpan? PreviewTime,
    TimeSpan ReferenceTime)
{
    /// <summary>The most different people shown on one board.</summary>
    public const int MaxPeople = 12;

    /// <summary>Gets the number of cards.</summary>
    public int CardCount => Columns * Rows;

    /// <summary>Gets a value indicating whether the player turns the cards face down by hand, without a time limit.</summary>
    public bool IsManualFlip => PreviewTime is null;

    /// <summary>Gets how the coasters lie on the table: in a grid on the early levels, scattered from level 5.</summary>
    public FindHugoBoardLayoutMode LayoutMode =>
        Level >= FindHugoLevelCatalog.FirstScatteredLevel ? FindHugoBoardLayoutMode.Scattered : FindHugoBoardLayoutMode.Grid;

    /// <summary>Gets a value indicating whether the coasters are scattered freely on the table.</summary>
    public bool IsScattered => LayoutMode == FindHugoBoardLayoutMode.Scattered;

    /// <summary>Gets the number of different people wanted for the board.</summary>
    public int PeopleCount => Math.Min(CardCount - TargetCopies + 1, MaxPeople);
}
