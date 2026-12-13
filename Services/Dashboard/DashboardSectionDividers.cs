using Erinnerfant.Models;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Which sections of the start page draw the faint line above their title (issue #81). The first visible section sits right
/// beneath the task bar or the Today panel, which set themselves apart, so its line is left out; the later sections keep it.
/// </summary>
public static class DashboardSectionDividers
{
    /// <summary>
    /// Gets the first section that is shown, in the order chosen by the admin, or <see langword="null"/> if none is shown.
    /// </summary>
    /// <param name="order">The sections in display order.</param>
    /// <param name="isVisible">Whether a section is shown.</param>
    public static DashboardSection? FirstVisible(IReadOnlyList<DashboardSection> order, Func<DashboardSection, bool> isVisible)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(isVisible);
        foreach (var section in order)
        {
            if (isVisible(section))
            {
                return section;
            }
        }

        return null;
    }

    /// <summary>Gets a value indicating whether <paramref name="section"/> draws its line: every shown section but the first one.</summary>
    public static bool ShowsDivider(DashboardSection section, DashboardSection? firstVisible) => section != firstVisible;
}
