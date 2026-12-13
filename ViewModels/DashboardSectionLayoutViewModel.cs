using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Rows of the start page sections in the order chosen by the admin (issue #72); read again whenever the start page appears.
/// </summary>
public sealed partial class DashboardSectionLayoutViewModel : ObservableObject
{
    private readonly IDashboardSectionOrderService _order;

    [ObservableProperty]
    private int contactsRow;

    [ObservableProperty]
    private int placesRow;

    [ObservableProperty]
    private int listsRow;

    [ObservableProperty]
    private int appsRow;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardSectionLayoutViewModel"/> class.
    /// </summary>
    public DashboardSectionLayoutViewModel(IDashboardSectionOrderService order)
    {
        _order = order;
        Refresh();
    }

    /// <summary>Gets the row of <paramref name="section"/> in the current order.</summary>
    public int RowOf(DashboardSection section) => section switch
    {
        DashboardSection.Contacts => ContactsRow,
        DashboardSection.Places => PlacesRow,
        DashboardSection.Lists => ListsRow,
        DashboardSection.Apps => AppsRow,
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null)
    };

    /// <summary>Reads the stored order again.</summary>
    public void Refresh()
    {
        var order = _order.Current;
        ContactsRow = Row(order, DashboardSection.Contacts);
        PlacesRow = Row(order, DashboardSection.Places);
        ListsRow = Row(order, DashboardSection.Lists);
        AppsRow = Row(order, DashboardSection.Apps);
    }

    private static int Row(IReadOnlyList<DashboardSection> order, DashboardSection section)
    {
        for (var i = 0; i < order.Count; i++)
        {
            if (order[i] == section)
            {
                return i;
            }
        }

        return order.Count;
    }
}
