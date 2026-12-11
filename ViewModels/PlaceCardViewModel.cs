using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One place in the admin list: a suggestion to keep, rename or delete, or a stored place to open.
/// </summary>
public partial class PlaceCardViewModel
{
    private readonly Func<PlaceCardViewModel, Task> _open;
    private readonly Func<PlaceCardViewModel, Task> _keep;
    private readonly Func<PlaceCardViewModel, Task> _rename;
    private readonly Func<PlaceCardViewModel, Task> _delete;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceCardViewModel"/> class.
    /// </summary>
    /// <param name="place">The place shown.</param>
    /// <param name="open">Opens the place for editing.</param>
    /// <param name="keep">Keeps a suggestion.</param>
    /// <param name="rename">Renames the place.</param>
    /// <param name="delete">Deletes the place.</param>
    public PlaceCardViewModel(
        Place place,
        Func<PlaceCardViewModel, Task> open,
        Func<PlaceCardViewModel, Task> keep,
        Func<PlaceCardViewModel, Task> rename,
        Func<PlaceCardViewModel, Task> delete)
    {
        ArgumentNullException.ThrowIfNull(place);
        Id = place.Id;
        Name = place.Name;
        Detail = PlacePresentation.GetDetail(place);
        Glyph = PlacePresentation.GetGlyph(place.Icon);
        _open = open;
        _keep = keep;
        _rename = rename;
        _delete = delete;
    }

    /// <summary>Gets the place's id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; }

    /// <summary>Gets the address or origin and the number of visits.</summary>
    public string Detail { get; }

    /// <summary>Gets the symbol.</summary>
    public string Glyph { get; }

    [RelayCommand]
    private Task Open() => _open(this);

    [RelayCommand]
    private Task Keep() => _keep(this);

    [RelayCommand]
    private Task Rename() => _rename(this);

    [RelayCommand]
    private Task Delete() => _delete(this);
}
