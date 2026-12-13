using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One place tile on the start page (issue #29) with a subtle picture, e.g. a house or a pharmacy cross.
/// A tap shows the place on the map, the three-dot button or a long press opens the shared action sheet (issue #64).
/// </summary>
public sealed partial class PlaceTileViewModel : ActionMenuItemViewModel
{
    private readonly Func<Task> _open;
    private readonly (double? Latitude, double? Longitude) _position;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceTileViewModel"/> class.
    /// </summary>
    /// <param name="place">The place shown.</param>
    /// <param name="open">Shows the place on the map.</param>
    /// <param name="actions">The secondary actions of the menu.</param>
    /// <param name="coordinator">Keeps only one menu open.</param>
    public PlaceTileViewModel(
        Place place,
        Func<Task> open,
        IEnumerable<(string Title, string Glyph, Func<Task> Run)> actions,
        WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        ArgumentNullException.ThrowIfNull(place);
        Id = place.Id;
        Name = place.Name;
        Detail = place.Address ?? string.Empty;
        Glyph = PlacePresentation.GetGlyph(place.Icon);
        Art = PlaceTileArtResolver.For(place.Icon);
        _position = (place.Latitude, place.Longitude);
        _open = open;
        SetMenuActions(actions);
    }

    /// <summary>Gets the place's id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the name.</summary>
    public string Name { get; }

    /// <summary>Gets the address; empty if unknown.</summary>
    public string Detail { get; }

    /// <summary>Gets a value indicating whether an address is shown.</summary>
    public bool HasDetail => Detail.Length > 0;

    /// <summary>Gets the place symbol.</summary>
    public string Glyph { get; }

    /// <summary>Gets the picture drawn on the tile.</summary>
    public PlaceTileArt Art { get; }

    /// <inheritdoc />
    public override string AccessibleName => Name;

    /// <inheritdoc />
    public override string MenuSubtitle => Detail;

    /// <summary>
    /// Gets a value indicating whether <paramref name="other"/> shows the same on the start page: the same place, name,
    /// address, symbol, position and menu (issue #54), so a reload can keep this instance. The menu actions open the
    /// position, so a moved place is no longer the same tile.
    /// </summary>
    public bool ShowsSameAs(PlaceTileViewModel other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id
            && Name == other.Name
            && Detail == other.Detail
            && Glyph == other.Glyph
            && Art == other.Art
            && _position == other._position
            && HasSameMenuAs(other);
    }

    /// <summary>Shows the place on the map.</summary>
    [RelayCommand]
    private Task OpenAsync() => _open();
}
