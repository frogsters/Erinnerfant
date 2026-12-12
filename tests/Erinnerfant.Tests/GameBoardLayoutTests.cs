using Erinnerfant.Controls;

namespace Erinnerfant.Tests;

/// <summary>Guards the scroll-free boards of issue #36: every card and piece fits typical phone viewports.</summary>
public class GameBoardLayoutTests
{
    private const double Gap = 6;
    private const double Aspect = 1.3;

    /// <summary>
    /// Card table space on typical portrait phones: the viewport minus status bar, title bar, page padding, the status card
    /// with "Karten umdrehen" and the compact footer.
    /// </summary>
    public static TheoryData<int, double, double> BoardsAndViewports()
    {
        var data = new TheoryData<int, double, double>();
        foreach (var (width, height) in new[] { (360d, 740d), (384d, 854d), (412d, 915d) })
        {
            var availableWidth = width - 24 - 16;
            var availableHeight = height - 24 - 56 - 16 - 150 - 64 - 16;
            for (var columns = 2; columns <= 5; columns++)
            {
                data.Add(columns, availableWidth, availableHeight);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BoardsAndViewports))]
    public void FindHugoBoard_FitsEveryCardOfTwoByTwoToFiveByFiveWithoutOverflow(int columns, double width, double height)
    {
        var board = GameBoardLayout.FitCards(width, height, columns, columns * columns, Gap, Aspect);

        Assert.Equal(columns, board.Rows);
        Assert.True(board.Width <= width + 0.001, $"{board.Width} > {width}");
        Assert.True(board.Height <= height + 0.001, $"{board.Height} > {height}");
        Assert.True(board.CardWidth >= 40, $"card of {board.CardWidth} is too small to tap");
        Assert.Equal(board.CardWidth * Aspect, board.CardHeight, 6);
    }

    [Fact]
    public void FitCards_UsesTheFullWidthWhenTheHeightAllowsIt()
    {
        var board = GameBoardLayout.FitCards(300, 2000, 2, 4, Gap, Aspect);

        Assert.Equal(147, board.CardWidth, 6);
        Assert.Equal(300, board.Width, 6);
    }

    [Fact]
    public void FitCards_ShrinksTheCardsToTheHeightOnShortScreens()
    {
        var board = GameBoardLayout.FitCards(340, 300, 5, 25, Gap, Aspect);

        Assert.Equal(300, board.Height, 6);
        Assert.True(board.Width < 340);
    }

    [Fact]
    public void FitCards_CountsAnIncompleteLastRow()
    {
        Assert.Equal(3, GameBoardLayout.FitCards(300, 600, 3, 7, Gap, Aspect).Rows);
    }

    [Theory]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity)]
    [InlineData(0, -1)]
    [InlineData(double.NaN, double.NaN)]
    public void FitCards_FallsBackToADefaultWidthWithoutAUsableSize(double width, double height)
    {
        var board = GameBoardLayout.FitCards(width, height, 2, 4, Gap, Aspect);

        Assert.Equal(GameBoardLayout.FallbackSide, board.Width, 6);
    }

    [Theory]
    [InlineData(344, 400, 344)]
    [InlineData(344, 250, 250)]
    [InlineData(double.PositiveInfinity, 250, 250)]
    [InlineData(344, double.PositiveInfinity, 344)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity, GameBoardLayout.FallbackSide)]
    public void FitSquare_TakesTheSmallerUsableSide(double width, double height, double expected)
    {
        Assert.Equal(expected, GameBoardLayout.FitSquare(width, height), 6);
    }
}
