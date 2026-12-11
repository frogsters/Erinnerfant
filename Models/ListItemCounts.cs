namespace Erinnerfant.Models;

/// <summary>
/// Number of entries of a <see cref="List"/> and how many of them are checked off.
/// </summary>
/// <param name="Total">All entries.</param>
/// <param name="Checked">Checked-off entries.</param>
public sealed record ListItemCounts(int Total, int Checked)
{
    /// <summary>Counts of a list without entries.</summary>
    public static ListItemCounts Empty { get; } = new(0, 0);
}
