using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One tile of the settings start page, opening a settings area.
/// </summary>
public partial class SettingsTileViewModel
{
    private readonly Func<string, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsTileViewModel"/> class.
    /// </summary>
    /// <param name="route">Sub-page route of the settings area, see <see cref="Services.Routes"/>.</param>
    /// <param name="title">Localized keyword of the area.</param>
    /// <param name="description">Localized short description of what the area contains.</param>
    /// <param name="glyph">Icon glyph from <see cref="Resources.Icons"/>.</param>
    /// <param name="open">Callback opening <paramref name="route"/>.</param>
    public SettingsTileViewModel(string route, string title, string description, string glyph, Func<string, Task> open)
    {
        Route = route;
        Title = title;
        Description = description;
        Glyph = glyph;
        _open = open;
    }

    /// <summary>Gets the sub-page route of the settings area.</summary>
    public string Route { get; }

    /// <summary>Gets the localized keyword of the area.</summary>
    public string Title { get; }

    /// <summary>Gets the localized short description.</summary>
    public string Description { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the name read by screen readers.</summary>
    public string AccessibleName =>
        string.Format(CultureInfo.CurrentCulture, AppResources.SettingsTileAccessibleNameFormat, Title, Description);

    [RelayCommand]
    private Task OpenAsync() => _open(Route);
}
