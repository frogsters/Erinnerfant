namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists the ordered quick-launch apps the admin chose for the start page and the app drawer (issue #38).
/// </summary>
public interface IQuickLaunchAppSettingsService
{
    /// <summary>Gets the chosen package names in the order they are shown.</summary>
    IReadOnlyList<string> PackageNames { get; }

    /// <summary>Raised after a new choice has been saved.</summary>
    event EventHandler<IReadOnlyList<string>>? Changed;

    /// <summary>Persists <paramref name="packageNames"/> in exactly this order and raises <see cref="Changed"/>.</summary>
    /// <param name="packageNames">Package names; invalid and duplicate names are dropped.</param>
    void Save(IReadOnlyList<string> packageNames);
}
