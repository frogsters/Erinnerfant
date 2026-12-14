using Erinnerfant.Models;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Persists which entries the admin put into the bottom navigation next to the fixed start entry (issue #98).
/// </summary>
public interface IBottomNavigationService
{
    /// <summary>Gets the current choice in display order; at most <see cref="BottomNavigationMenu.MaxItems"/> different entries.</summary>
    IReadOnlyList<BottomNavigationItem> Current { get; }

    /// <summary>Gets a value indicating whether the choice differs from the default.</summary>
    bool IsCustom { get; }

    /// <summary>Raised after a new choice has been saved.</summary>
    event EventHandler<IReadOnlyList<BottomNavigationItem>>? Changed;

    /// <summary>Persists <paramref name="items"/> after removing unknown and repeated entries and raises <see cref="Changed"/>.</summary>
    void Save(IReadOnlyList<BottomNavigationItem> items);

    /// <summary>Returns to the default choice.</summary>
    void Reset();
}
