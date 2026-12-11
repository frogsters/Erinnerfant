namespace Erinnerfant.Models;

/// <summary>
/// A list together with its progress, as shown in the list overview.
/// </summary>
/// <param name="List">The list.</param>
/// <param name="Counts">Number of all and of checked-off entries.</param>
public sealed record ListSummary(List List, ListItemCounts Counts);
