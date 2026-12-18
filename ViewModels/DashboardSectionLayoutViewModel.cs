using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Rows of the start page sections in the order chosen by the admin (issue #72); read again whenever the start page appears.
/// </summary>
public sealed partial class DashboardSectionLayoutViewModel : ObservableObject
{
    private readonly IDashboardSectionOrderService _order;
    private Func<DashboardSection, bool>? _isVisible;

    [ObservableProperty]
    private int contactsRow;

    [ObservableProperty]
    private int placesRow;

    [ObservableProperty]
    private int listsRow;

    [ObservableProperty]
    private int appsRow;

    [ObservableProperty]
    private int appointmentsRow;

    [ObservableProperty]
    private int galleryPhotosRow;

    [ObservableProperty]
    private bool appointmentsShowsDivider = true;

    [ObservableProperty]
    private bool galleryPhotosShowsDivider = true;

    [ObservableProperty]
    private bool contactsShowsDivider = true;

    [ObservableProperty]
    private bool placesShowsDivider = true;

    [ObservableProperty]
    private bool listsShowsDivider = true;

    [ObservableProperty]
    private bool appsShowsDivider = true;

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
        DashboardSection.Appointments => AppointmentsRow,
        DashboardSection.GalleryPhotos => GalleryPhotosRow,
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null)
    };

    /// <summary>
    /// Starts following which sections are shown, so the first visible one can leave out its line (issue #81).
    /// </summary>
    /// <param name="isVisible">Whether a section is shown.</param>
    public void TrackVisibility(Func<DashboardSection, bool> isVisible)
    {
        _isVisible = isVisible;
        Refresh();
    }

    /// <summary>Reads the stored order again and updates which section leaves out its line.</summary>
    public void Refresh()
    {
        var order = _order.Current;
        var first = _isVisible is null ? null : DashboardSectionDividers.FirstVisible(order, _isVisible);
        ContactsShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.Contacts, first);
        PlacesShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.Places, first);
        ListsShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.Lists, first);
        AppsShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.Apps, first);
        AppointmentsShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.Appointments, first);
        GalleryPhotosShowsDivider = DashboardSectionDividers.ShowsDivider(DashboardSection.GalleryPhotos, first);
        ContactsRow = Row(order, DashboardSection.Contacts);
        PlacesRow = Row(order, DashboardSection.Places);
        ListsRow = Row(order, DashboardSection.Lists);
        AppsRow = Row(order, DashboardSection.Apps);
        AppointmentsRow = Row(order, DashboardSection.Appointments);
        GalleryPhotosRow = Row(order, DashboardSection.GalleryPhotos);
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
