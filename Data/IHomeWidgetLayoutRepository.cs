using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Data;

/// <summary>
/// Persists and retrieves the caregiver-configured start-page widget layout (issue #149).
/// </summary>
public interface IHomeWidgetLayoutRepository
{
    /// <summary>Raised whenever the stored widget layout changes.</summary>
    event EventHandler? LayoutChanged;

    /// <summary>Gets all stored widget instances ordered by <see cref="HomeWidgetInstance.Position"/>.</summary>
    Task<IReadOnlyList<HomeWidgetInstance>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Gets one widget instance by identifier, or <c>null</c> if not found.</summary>
    Task<HomeWidgetInstance?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Gets the first widget instance of <paramref name="typeKey"/>, or <c>null</c> if none exists.</summary>
    Task<HomeWidgetInstance?> GetFirstByTypeAsync(string typeKey, CancellationToken ct = default);

    /// <summary>Gets a value indicating whether at least one widget instance is stored.</summary>
    Task<bool> HasAnyAsync(CancellationToken ct = default);

    /// <summary>Inserts or updates one widget instance.</summary>
    Task SaveAsync(HomeWidgetInstance instance, CancellationToken ct = default);

    /// <summary>Replaces the entire layout in a single transaction, normalizing positions from 0.</summary>
    Task ReplaceAllAsync(IReadOnlyList<HomeWidgetInstance> instances, CancellationToken ct = default);

    /// <summary>Deletes one widget instance and re-indexes remaining positions.</summary>
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
