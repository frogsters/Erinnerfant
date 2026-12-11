using System.Globalization;
using System.Text;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The pure game logic of the picture puzzle (issue #27): which piece lies on which slot and how far it is turned,
/// seeded shuffling, moving pieces by swapping slots, quarter turns, completion detection and saving the state.
/// Slots and pieces are numbered row by row; piece <c>n</c> belongs on slot <c>n</c> without rotation.
/// </summary>
public sealed class ImagePuzzleBoard
{
    private const int QuarterTurns = 4;
    private readonly int[] _pieces;
    private readonly int[] _rotations;

    private ImagePuzzleBoard(int gridSize, bool allowsRotation, int[] pieces, int[] rotations, int minimumMoves, int moves)
    {
        GridSize = gridSize;
        AllowsRotation = allowsRotation;
        _pieces = pieces;
        _rotations = rotations;
        MinimumMoves = minimumMoves;
        Moves = moves;
    }

    /// <summary>Gets the number of rows and columns.</summary>
    public int GridSize { get; }

    /// <summary>Gets the number of pieces and slots.</summary>
    public int PieceCount => _pieces.Length;

    /// <summary>Gets a value indicating whether pieces can be turned.</summary>
    public bool AllowsRotation { get; }

    /// <summary>Gets the number of moves and turns so far.</summary>
    public int Moves { get; private set; }

    /// <summary>Gets the fewest moves and turns that solve the shuffled board, the yardstick of the move efficiency.</summary>
    public int MinimumMoves { get; }

    /// <summary>Gets the number of pieces on their own slot without rotation.</summary>
    public int CorrectCount => Enumerable.Range(0, PieceCount).Count(IsCorrect);

    /// <summary>Gets a value indicating whether every piece is on its own slot without rotation.</summary>
    public bool IsSolved => CorrectCount == PieceCount;

    /// <summary>
    /// Creates a shuffled board. The same grid size, rotation setting and seed always give the same board; at least half
    /// of the pieces start away from their slot and the board never starts solved.
    /// </summary>
    public static ImagePuzzleBoard CreateShuffled(int gridSize, bool rotatePieces, int seed)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(gridSize, 2);
        var count = gridSize * gridSize;
        var random = new DeterministicRandom(seed);
        var pieces = Enumerable.Range(0, count).ToArray();
        var rotations = new int[count];
        do
        {
            for (var i = count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
            }

            for (var i = 0; i < count; i++)
            {
                rotations[i] = rotatePieces ? random.Next(QuarterTurns) : 0;
            }
        }
        while (pieces.Where((piece, slot) => piece == slot).Count() > count / 2
            || (rotatePieces && rotations.All(r => r == 0)));

        return new ImagePuzzleBoard(gridSize, rotatePieces, pieces, rotations, CountMinimumMoves(pieces, rotations), moves: 0);
    }

    /// <summary>Restores a board saved with <see cref="SaveState"/>.</summary>
    /// <exception cref="FormatException">The state does not describe a valid board of this size.</exception>
    public static ImagePuzzleBoard Restore(int gridSize, bool allowsRotation, string state, int moves)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(gridSize, 2);
        ArgumentNullException.ThrowIfNull(state);
        var parts = state.Split('|');
        var cells = parts.Length == 2 ? parts[1].Split(',') : [];
        var count = gridSize * gridSize;
        if (cells.Length != count || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var minimumMoves))
        {
            throw new FormatException("The saved puzzle does not match the grid size.");
        }

        var pieces = new int[count];
        var rotations = new int[count];
        for (var slot = 0; slot < count; slot++)
        {
            var cell = cells[slot].Split(':');
            if (cell.Length != 2
                || !int.TryParse(cell[0], NumberStyles.None, CultureInfo.InvariantCulture, out pieces[slot])
                || !int.TryParse(cell[1], NumberStyles.None, CultureInfo.InvariantCulture, out rotations[slot])
                || pieces[slot] >= count
                || rotations[slot] >= QuarterTurns
                || (!allowsRotation && rotations[slot] != 0))
            {
                throw new FormatException($"Slot {slot} of the saved puzzle is invalid.");
            }
        }

        if (pieces.Distinct().Count() != count)
        {
            throw new FormatException("A piece of the saved puzzle is missing.");
        }

        return new ImagePuzzleBoard(gridSize, allowsRotation, pieces, rotations, minimumMoves, Math.Max(0, moves));
    }

    /// <summary>Gets the piece lying on <paramref name="slot"/>.</summary>
    public int GetPieceAt(int slot) => _pieces[CheckSlot(slot)];

    /// <summary>Gets how many quarter turns clockwise the piece on <paramref name="slot"/> is turned, from 0 to 3.</summary>
    public int GetQuarterTurnsAt(int slot) => _rotations[CheckSlot(slot)];

    /// <summary>Gets a value indicating whether the piece on <paramref name="slot"/> belongs there and is not turned.</summary>
    public bool IsCorrect(int slot) => _pieces[CheckSlot(slot)] == slot && _rotations[slot] == 0;

    /// <summary>
    /// Moves the piece of <paramref name="fromSlot"/> onto <paramref name="toSlot"/>; the piece lying there takes the
    /// freed slot. Counts as one move.
    /// </summary>
    /// <returns><c>false</c> if nothing changed, e.g. the same slot or a solved board.</returns>
    public bool Move(int fromSlot, int toSlot)
    {
        CheckSlot(fromSlot);
        CheckSlot(toSlot);
        if (fromSlot == toSlot || IsSolved)
        {
            return false;
        }

        (_pieces[fromSlot], _pieces[toSlot]) = (_pieces[toSlot], _pieces[fromSlot]);
        (_rotations[fromSlot], _rotations[toSlot]) = (_rotations[toSlot], _rotations[fromSlot]);
        Moves++;
        return true;
    }

    /// <summary>Turns the piece on <paramref name="slot"/> a quarter clockwise. Counts as one move.</summary>
    /// <returns><c>false</c> if the level does not turn pieces or the board is solved.</returns>
    public bool Rotate(int slot)
    {
        CheckSlot(slot);
        if (!AllowsRotation || IsSolved)
        {
            return false;
        }

        _rotations[slot] = (_rotations[slot] + 1) % QuarterTurns;
        Moves++;
        return true;
    }

    /// <summary>Saves the positions and turns, e.g. <c>5|2:0,0:1,…</c>, for <see cref="Restore"/>.</summary>
    public string SaveState()
    {
        var builder = new StringBuilder();
        builder.Append(MinimumMoves.ToString(CultureInfo.InvariantCulture)).Append('|');
        for (var slot = 0; slot < PieceCount; slot++)
        {
            if (slot > 0)
            {
                builder.Append(',');
            }

            builder.Append(_pieces[slot].ToString(CultureInfo.InvariantCulture))
                .Append(':')
                .Append(_rotations[slot].ToString(CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    /// <summary>
    /// Fewest swaps that sort the permutation (pieces minus its cycles) plus the clockwise quarter turns back to zero.
    /// </summary>
    private static int CountMinimumMoves(int[] pieces, int[] rotations)
    {
        var visited = new bool[pieces.Length];
        var cycles = 0;
        for (var start = 0; start < pieces.Length; start++)
        {
            if (visited[start])
            {
                continue;
            }

            cycles++;
            for (var slot = start; !visited[slot]; slot = pieces[slot])
            {
                visited[slot] = true;
            }
        }

        return pieces.Length - cycles + rotations.Sum(r => (QuarterTurns - r) % QuarterTurns);
    }

    private int CheckSlot(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, _pieces.Length);
        return slot;
    }
}
