namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists the ordered apps the admin approved (issue #38) and which of them are favorites on the start page (issue #65);
/// the app drawer always offers every approved app.
/// </summary>
public interface IQuickLaunchAppSettingsService
{
    /// <summary>Gets the approved package names in the order they are shown.</summary>
    IReadOnlyList<string> PackageNames { get; }

    /// <summary>Gets the approved package names shown as tiles on the start page, in the order of <see cref="PackageNames"/>.</summary>
    IReadOnlyList<string> FavoritePackageNames { get; }

    /// <summary>Raised after a new choice has been saved; carries the approved package names.</summary>
    event EventHandler<IReadOnlyList<string>>? Changed;

    /// <summary>Persists <paramref name="packageNames"/> in exactly this order with their favorites and raises <see cref="Changed"/>.</summary>
    /// <param name="packageNames">Approved package names; invalid and duplicate names are dropped.</param>
    /// <param name="favoritePackageNames">Package names shown on the start page; names that are not approved are dropped.</param>
    void Save(IReadOnlyList<string> packageNames, IReadOnlyCollection<string> favoritePackageNames);
}
