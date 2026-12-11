using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One slot of the picture puzzle board with the piece lying on it. The view cuts the piece out of the photo by its
/// <see cref="SourceRow"/> and <see cref="SourceColumn"/> and turns it by <see cref="Rotation"/>.
/// </summary>
public sealed partial class PuzzlePieceViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SourceRow), nameof(SourceColumn), nameof(AccessibleText))]
    private int pieceIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Rotation))]
    private int quarterTurns;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsCorrectFrame), nameof(AccessibleText))]
    private bool isCorrect;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleText))]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuzzlePieceViewModel"/> class.
    /// </summary>
    /// <param name="slot">The slot, numbered row by row from 0.</param>
    /// <param name="gridSize">The number of rows and columns.</param>
    /// <param name="showsHelperGrid">Whether correctly placed pieces get a green frame.</param>
    public PuzzlePieceViewModel(int slot, int gridSize, bool showsHelperGrid)
    {
        Slot = slot;
        GridSize = gridSize;
        ShowsHelperGrid = showsHelperGrid;
    }

    /// <summary>Gets the slot, numbered row by row from 0.</summary>
    public int Slot { get; }

    /// <summary>Gets the number of rows and columns.</summary>
    public int GridSize { get; }

    /// <summary>Gets a value indicating whether the level shows the helper grid.</summary>
    public bool ShowsHelperGrid { get; }

    /// <summary>Gets the row of the slot.</summary>
    public int Row => Slot / GridSize;

    /// <summary>Gets the column of the slot.</summary>
    public int Column => Slot % GridSize;

    /// <summary>Gets the row of the photo the piece was cut from.</summary>
    public int SourceRow => PieceIndex / GridSize;

    /// <summary>Gets the column of the photo the piece was cut from.</summary>
    public int SourceColumn => PieceIndex % GridSize;

    /// <summary>Gets the clockwise rotation of the piece in degrees.</summary>
    public double Rotation => QuarterTurns * 90;

    /// <summary>Gets a value indicating whether the green frame of a correctly placed piece is shown.</summary>
    public bool ShowsCorrectFrame => ShowsHelperGrid && IsCorrect;

    /// <summary>Gets the text screen readers read for the slot.</summary>
    public string AccessibleText
    {
        get
        {
            var text = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzlePieceDescriptionFormat, Slot + 1, GridSize * GridSize);
            if (ShowsCorrectFrame)
            {
                text += AppResources.PuzzlePieceCorrectSuffix;
            }

            return IsSelected ? text + AppResources.PuzzlePieceSelectedSuffix : text;
        }
    }

    /// <summary>Updates the piece lying on the slot.</summary>
    public void Update(int pieceIndex, int quarterTurns, bool isCorrect)
    {
        PieceIndex = pieceIndex;
        QuarterTurns = quarterTurns;
        IsCorrect = isCorrect;
    }
}
