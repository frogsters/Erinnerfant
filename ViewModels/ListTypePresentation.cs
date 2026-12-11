using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized name and icon of each <see cref="ListType"/>.
/// </summary>
public static class ListTypePresentation
{
    /// <summary>Gets all list types in display order.</summary>
    public static IReadOnlyList<ListType> All { get; } = Enum.GetValues<ListType>();

    /// <summary>Gets the localized name of <paramref name="type"/>.</summary>
    public static string GetName(ListType type) => type switch
    {
        ListType.Shopping => AppResources.ListTypeShopping,
        ListType.Packing => AppResources.ListTypePacking,
        ListType.Tasks => AppResources.ListTypeTasks,
        ListType.Errands => AppResources.ListTypeErrands,
        ListType.Medications => AppResources.ListTypeMedications,
        ListType.Other => AppResources.ListTypeOther,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown list type.")
    };

    /// <summary>Gets the icon glyph of <paramref name="type"/>.</summary>
    public static string GetGlyph(ListType type) => type switch
    {
        ListType.Shopping => Icons.ListShopping,
        ListType.Packing => Icons.ListPacking,
        ListType.Tasks => Icons.ListTasks,
        ListType.Errands => Icons.ListErrands,
        ListType.Medications => Icons.ListMedications,
        ListType.Other => Icons.ListOther,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown list type.")
    };
}
