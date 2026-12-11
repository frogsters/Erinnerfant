namespace Erinnerfant.ViewModels;

/// <summary>
/// A piece dragged from one slot of the picture puzzle onto another.
/// </summary>
/// <param name="FromSlot">The slot the piece was dragged from.</param>
/// <param name="ToSlot">The slot it was dropped on.</param>
public sealed record PuzzleMove(int FromSlot, int ToSlot);
