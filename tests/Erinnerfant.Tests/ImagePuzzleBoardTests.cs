using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

public class ImagePuzzleBoardTests
{
    [Fact]
    public void DeterministicRandom_GivesTheSameSequenceForTheSameSeed()
    {
        var first = new DeterministicRandom(42);
        var second = new DeterministicRandom(42);
        var other = new DeterministicRandom(43);

        var a = Enumerable.Range(0, 20).Select(_ => first.Next(1000)).ToArray();
        var b = Enumerable.Range(0, 20).Select(_ => second.Next(1000)).ToArray();
        var c = Enumerable.Range(0, 20).Select(_ => other.Next(1000)).ToArray();

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.All(a, n => Assert.InRange(n, 0, 999));
    }

    [Fact]
    public void DeterministicRandom_RejectsAnEmptyRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeterministicRandom(1).Next(0));
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    public void CreateShuffled_IsReproducibleAndNeverStartsSolved(int gridSize, bool rotate)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var board = ImagePuzzleBoard.CreateShuffled(gridSize, rotate, seed);
            var again = ImagePuzzleBoard.CreateShuffled(gridSize, rotate, seed);

            Assert.Equal(board.SaveState(), again.SaveState());
            Assert.False(board.IsSolved);
            Assert.True(board.CorrectCount <= board.PieceCount / 2);
            Assert.Equal(gridSize * gridSize, board.PieceCount);
            Assert.Equal(0, board.Moves);
            Assert.True(board.MinimumMoves > 0);
            Assert.Equal(
                Enumerable.Range(0, board.PieceCount),
                Enumerable.Range(0, board.PieceCount).Select(board.GetPieceAt).Order());
        }
    }

    [Fact]
    public void CreateShuffled_WithoutRotationNeverTurnsAPiece()
    {
        var board = ImagePuzzleBoard.CreateShuffled(4, rotatePieces: false, seed: 7);

        Assert.All(Enumerable.Range(0, board.PieceCount), slot => Assert.Equal(0, board.GetQuarterTurnsAt(slot)));
        Assert.False(board.Rotate(0));
    }

    [Fact]
    public void CreateShuffled_WithRotationTurnsAtLeastOnePiece()
    {
        var board = ImagePuzzleBoard.CreateShuffled(3, rotatePieces: true, seed: 7);

        Assert.Contains(Enumerable.Range(0, board.PieceCount), slot => board.GetQuarterTurnsAt(slot) != 0);
    }

    [Fact]
    public void CreateShuffled_RejectsGridsSmallerThanTwo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImagePuzzleBoard.CreateShuffled(1, false, 1));
    }

    [Fact]
    public void Move_SwapsTwoSlotsAndCountsOneMove()
    {
        var board = ImagePuzzleBoard.CreateShuffled(3, rotatePieces: true, seed: 3);
        var (a, b) = (board.GetPieceAt(0), board.GetPieceAt(4));
        var (ra, rb) = (board.GetQuarterTurnsAt(0), board.GetQuarterTurnsAt(4));

        Assert.True(board.Move(0, 4));

        Assert.Equal(b, board.GetPieceAt(0));
        Assert.Equal(a, board.GetPieceAt(4));
        Assert.Equal(rb, board.GetQuarterTurnsAt(0));
        Assert.Equal(ra, board.GetQuarterTurnsAt(4));
        Assert.Equal(1, board.Moves);
        Assert.False(board.Move(2, 2));
        Assert.Equal(1, board.Moves);
    }

    [Fact]
    public void Rotate_TurnsAQuarterClockwiseAndWrapsAround()
    {
        var board = ImagePuzzleBoard.CreateShuffled(3, rotatePieces: true, seed: 11);
        var start = board.GetQuarterTurnsAt(1);

        for (var i = 1; i <= 4; i++)
        {
            Assert.True(board.Rotate(1));
            Assert.Equal((start + i) % 4, board.GetQuarterTurnsAt(1));
        }

        Assert.Equal(4, board.Moves);
    }

    [Fact]
    public void Solving_WithTheMinimumMovesFinishesTheBoardAndStopsFurtherMoves()
    {
        var board = ImagePuzzleBoard.CreateShuffled(4, rotatePieces: true, seed: 99);

        Solve(board);

        Assert.True(board.IsSolved);
        Assert.Equal(board.PieceCount, board.CorrectCount);
        Assert.Equal(board.MinimumMoves, board.Moves);
        Assert.False(board.Move(0, 1));
        Assert.False(board.Rotate(0));
    }

    [Fact]
    public void SaveState_RestoresTheSameBoard()
    {
        var board = ImagePuzzleBoard.CreateShuffled(4, rotatePieces: true, seed: 5);
        board.Move(0, 15);
        board.Rotate(3);

        var restored = ImagePuzzleBoard.Restore(4, allowsRotation: true, board.SaveState(), board.Moves);

        Assert.Equal(board.SaveState(), restored.SaveState());
        Assert.Equal(board.Moves, restored.Moves);
        Assert.Equal(board.MinimumMoves, restored.MinimumMoves);
        Assert.Equal(board.CorrectCount, restored.CorrectCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("x|0:0")]
    [InlineData("3|0:0,1:0,2:0")]
    [InlineData("3|0:0,1:0,2:0,3:0,4:0,5:0,6:0,7:0,7:0")]
    [InlineData("3|0:0,1:0,2:0,3:0,4:0,5:0,6:0,7:0,9:0")]
    [InlineData("3|0:4,1:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0")]
    [InlineData("3|0:1,1:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0")]
    [InlineData("3|0:-1,1:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0")]
    public void Restore_RejectsBrokenStates(string state)
    {
        Assert.Throws<FormatException>(() => ImagePuzzleBoard.Restore(3, allowsRotation: false, state, moves: 0));
    }

    [Fact]
    public void Slots_OutsideTheBoardAreRejected()
    {
        var board = ImagePuzzleBoard.CreateShuffled(3, rotatePieces: false, seed: 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => board.GetPieceAt(9));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.Move(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.Rotate(9));
    }

    /// <summary>Solves a board with exactly its minimum moves: turns first, then swaps along the cycles.</summary>
    internal static void Solve(ImagePuzzleBoard board)
    {
        for (var slot = 0; slot < board.PieceCount; slot++)
        {
            while (board.GetQuarterTurnsAt(slot) != 0)
            {
                board.Rotate(slot);
            }
        }

        for (var slot = 0; slot < board.PieceCount; slot++)
        {
            while (board.GetPieceAt(slot) != slot)
            {
                board.Move(slot, board.GetPieceAt(slot));
            }
        }
    }
}
