using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists the order of the start page sections chosen by the admin for this user (issue #72).
/// </summary>
public interface IDashboardSectionOrderService
{
    /// <summary>Gets the current order; always every section exactly once.</summary>
    IReadOnlyList<DashboardSection> Current { get; }

    /// <summary>Gets a value indicating whether the order differs from the default.</summary>
    bool IsCustom { get; }

    /// <summary>Raised after a new order has been saved.</summary>
    event EventHandler<IReadOnlyList<DashboardSection>>? Changed;

    /// <summary>Persists <paramref name="order"/>, completed with missing sections, and raises <see cref="Changed"/>.</summary>
    void Save(IReadOnlyList<DashboardSection> order);

    /// <summary>Returns to the default order.</summary>
    void Reset();
}
