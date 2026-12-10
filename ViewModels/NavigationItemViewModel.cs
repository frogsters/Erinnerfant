using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry of the flyout menu.
/// </summary>
public partial class NavigationItemViewModel : ObservableObject
{
    private readonly Func<string, Task> _navigate;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationItemViewModel"/> class.
    /// </summary>
    /// <param name="route">Target route, see <see cref="Services.Routes"/>.</param>
    /// <param name="title">Localized caption.</param>
    /// <param name="glyph">Icon glyph from <see cref="Resources.Icons"/>.</param>
    /// <param name="navigate">Callback performing the navigation.</param>
    public NavigationItemViewModel(string route, string title, string glyph, Func<string, Task> navigate)
    {
        Route = route;
        Title = title;
        Glyph = glyph;
        _navigate = navigate;
    }

    /// <summary>Gets the target route.</summary>
    public string Route { get; }

    /// <summary>Gets the localized caption.</summary>
    public string Title { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph { get; }

    [RelayCommand]
    private Task OpenAsync() => _navigate(Route);
}
