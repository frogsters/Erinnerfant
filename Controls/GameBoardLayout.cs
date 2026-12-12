namespace Erinnerfant.Controls;

/// <summary>The size of a card board that fits its container, see <see cref="GameBoardLayout.FitCards"/>.</summary>
/// <param name="CardWidth">The width of one card.</param>
/// <param name="CardHeight">The height of one card.</param>
/// <param name="Width">The width of the whole board.</param>
/// <param name="Height">The height of the whole board.</param>
/// <param name="Rows">The number of card rows.</param>
public readonly record struct CardBoardMetrics(double CardWidth, double CardHeight, double Width, double Height, int Rows);

/// <summary>
/// Sizes the game boards (issue #36) so they always fit the available width and height: every card or piece stays in view
/// during play and no game needs to scroll. Free of MAUI types so the rules can be unit tested.
/// </summary>
public static class GameBoardLayout
{
    /// <summary>The side used when the container gives no usable size, e.g. while it is measured unconstrained.</summary>
    public const double FallbackSide = 320;

    /// <summary>
    /// Fits <paramref name="count"/> cards in <paramref name="columns"/> columns into the available space; the card width
    /// is the smaller of what the width and what the height allow.
    /// </summary>
    /// <param name="availableWidth">The available width; infinite or non-positive values fall back to <see cref="FallbackSide"/>.</param>
    /// <param name="availableHeight">The available height; infinite or non-positive values leave the height unconstrained.</param>
    /// <param name="columns">The number of columns.</param>
    /// <param name="count">The number of cards.</param>
    /// <param name="gap">The gap between two cards.</param>
    /// <param name="aspect">The card height divided by its width.</param>
    /// <returns>The card and board size.</returns>
    public static CardBoardMetrics FitCards(double availableWidth, double availableHeight, int columns, int count, double gap, double aspect)
    {
        columns = Math.Max(1, columns);
        var rows = Math.Max(1, (int)Math.Ceiling(Math.Max(0, count) / (double)columns));
        var width = IsUsable(availableWidth) ? availableWidth : FallbackSide;
        var cardWidth = Math.Max(0, (width - ((columns - 1) * gap)) / columns);
        if (IsUsable(availableHeight) && aspect > 0)
        {
            var cardWidthByHeight = Math.Max(0, (availableHeight - ((rows - 1) * gap)) / rows) / aspect;
            cardWidth = Math.Min(cardWidth, cardWidthByHeight);
        }

        var cardHeight = cardWidth * aspect;
        return new CardBoardMetrics(
            cardWidth,
            cardHeight,
            (columns * cardWidth) + ((columns - 1) * gap),
            (rows * cardHeight) + ((rows - 1) * gap),
            rows);
    }

    /// <summary>Returns the side of the largest square that fits the available space.</summary>
    /// <param name="availableWidth">The available width.</param>
    /// <param name="availableHeight">The available height.</param>
    /// <returns>The smaller usable side, or <see cref="FallbackSide"/> when neither is usable.</returns>
    public static double FitSquare(double availableWidth, double availableHeight) =>
        (IsUsable(availableWidth), IsUsable(availableHeight)) switch
        {
            (true, true) => Math.Min(availableWidth, availableHeight),
            (true, false) => availableWidth,
            (false, true) => availableHeight,
            _ => FallbackSide,
        };

    private static bool IsUsable(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
}
