namespace Erinnerfant.Models;

/// <summary>
/// A list together with all of its entries.
/// </summary>
/// <param name="List">The list.</param>
/// <param name="Items">Entries ordered by <see cref="ListItem.SortOrder"/>, checked ones included.</param>
public sealed record ListDetails(List List, IReadOnlyList<ListItem> Items);
