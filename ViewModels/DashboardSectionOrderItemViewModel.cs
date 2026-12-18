using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>One section in the admin's order of the start page (issue #72) with its up and down buttons.</summary>
public sealed partial class DashboardSectionOrderItemViewModel
{
    private readonly Action<DashboardSection, int> _move;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardSectionOrderItemViewModel"/> class.
    /// </summary>
    public DashboardSectionOrderItemViewModel(DashboardSection section, int position, int count, Action<DashboardSection, int> move)
    {
        Section = section;
        Position = position;
        CanMoveUp = position > 0;
        CanMoveDown = position < count - 1;
        _move = move;
    }

    /// <summary>Gets the section.</summary>
    public DashboardSection Section { get; }

    /// <summary>Gets the position, starting at 0.</summary>
    public int Position { get; }

    /// <summary>Gets the name, the same as the section title on the start page.</summary>
    public string Title => TitleOf(Section);

    /// <summary>Gets the position as shown, starting at 1.</summary>
    public string PositionText => (Position + 1).ToString(CultureInfo.CurrentCulture);

    /// <summary>Gets a value indicating whether the section can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether the section can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Gets the screen reader text of the up button.</summary>
    public string MoveUpDescription => string.Format(CultureInfo.CurrentCulture, AppResources.DashboardSectionMoveUpFormat, Title);

    /// <summary>Gets the screen reader text of the down button.</summary>
    public string MoveDownDescription => string.Format(CultureInfo.CurrentCulture, AppResources.DashboardSectionMoveDownFormat, Title);

    /// <summary>Gets the title of <paramref name="section"/>.</summary>
    public static string TitleOf(DashboardSection section) => section switch
    {
        DashboardSection.Contacts => AppResources.DashboardContactsTitle,
        DashboardSection.Places => AppResources.DashboardPlacesTitle,
        DashboardSection.Lists => AppResources.DashboardListsTitle,
        DashboardSection.Apps => AppResources.DashboardAppsTitle,
        DashboardSection.Appointments => AppResources.DashboardAppointmentsTitle,
        DashboardSection.GalleryPhotos => AppResources.DashboardGalleryTitle,
        _ => section.ToString()
    };

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => _move(Section, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => _move(Section, 1);
}
