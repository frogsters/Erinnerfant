using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Places;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry of the places overview (issue #77): a pin on the map and, for places and vehicles, a fold-out row of the
/// list that shows the map of the place.
/// </summary>
public sealed partial class PlaceOverviewRowViewModel : ActionMenuItemViewModel
{
    private readonly Func<PlaceOverviewRowViewModel, Task> _navigate;
    private readonly Action<PlaceOverviewRowViewModel> _showOnMap;

    [ObservableProperty]
    private bool isExpanded;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceOverviewRowViewModel"/> class.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <param name="actions">The actions of the action sheet.</param>
    /// <param name="navigate">Opens the directions to the place.</param>
    /// <param name="showOnMap">Shows the place on the large map.</param>
    /// <param name="coordinator">Keeps only one action sheet open.</param>
    public PlaceOverviewRowViewModel(
        PlaceOverviewItem item,
        IEnumerable<(string Title, string Glyph, Func<Task> Run)> actions,
        Func<PlaceOverviewRowViewModel, Task> navigate,
        Action<PlaceOverviewRowViewModel> showOnMap,
        WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        ArgumentNullException.ThrowIfNull(item);
        Item = item;
        _navigate = navigate;
        _showOnMap = showOnMap;
        SetMenuActions(actions);
    }

    /// <summary>Gets the entry.</summary>
    public PlaceOverviewItem Item { get; }

    /// <summary>Gets the name shown.</summary>
    public string Name => Item.Name;

    /// <summary>Gets the icon of the row.</summary>
    public string Glyph => Item.Kind == PlaceOverviewKind.Vehicle ? Icons.Car : Icons.Place;

    /// <summary>Gets a value indicating whether the entry has a position on the map.</summary>
    public bool HasPosition => Item.HasPosition;

    /// <summary>Gets a value indicating whether the hint about the missing position is shown.</summary>
    public bool HasNoPosition => !Item.HasPosition;

    /// <summary>Gets the latitude, or zero without a position.</summary>
    public double Latitude => Item.Position?.Latitude ?? 0;

    /// <summary>Gets the longitude, or zero without a position.</summary>
    public double Longitude => Item.Position?.Longitude ?? 0;

    /// <summary>Gets the detection radius in meters.</summary>
    public double RadiusMeters => Item.RadiusMeters;

    /// <summary>Gets the visits line, e.g. "5 Besuche · zuletzt 12.12., 14:05".</summary>
    public string VisitsText => Item.LastVisitLocal is { } last
        ? string.Format(CultureInfo.CurrentCulture, AppResources.PlacesOverviewVisitsFormat, Item.VisitCount, last.ToString("g", CultureInfo.CurrentCulture))
        : AppResources.PlacesOverviewVisitsNone;

    /// <inheritdoc />
    public override string AccessibleName => Item.Name;

    /// <inheritdoc />
    public override string MenuSubtitle => Item.Address is { Length: > 0 } address ? address + " · " + VisitsText : VisitsText;

    /// <summary>Folds the row out or in.</summary>
    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    /// <summary>Opens the directions to the place.</summary>
    [RelayCommand]
    private Task NavigateAsync() => _navigate(this);

    /// <summary>Shows the place on the large map.</summary>
    [RelayCommand]
    private void ShowOnMap() => _showOnMap(this);
}
