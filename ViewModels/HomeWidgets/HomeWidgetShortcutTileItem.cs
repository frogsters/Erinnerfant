using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One pure app-icon tile inside a <c>shortcuts.appIcons</c> start-page section (issue #160).
/// Represents either an internal Erinnerfant area or a custom URL shortcut.
/// </summary>
public sealed class HomeWidgetShortcutTileItem
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetShortcutTileItem"/> class.</summary>
    public HomeWidgetShortcutTileItem(
        Guid id,
        string title,
        string glyph,
        string accentColorHex,
        string? iconPath,
        Func<Task> openAction)
    {
        Id = id;
        Title = title;
        Glyph = glyph;
        AccentColorHex = accentColorHex;
        IconPath = iconPath;
        HasIconImage = !string.IsNullOrWhiteSpace(iconPath) && File.Exists(iconPath);
        AccessibleName = title;
        OpenCommand = new AsyncRelayCommand(openAction);
    }

    /// <summary>Gets the stable shortcut entry identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the short label shown underneath the rounded icon.</summary>
    public string Title { get; }

    /// <summary>Gets the Material Icons glyph used when no image file is shown.</summary>
    public string Glyph { get; }

    /// <summary>Gets the hex accent background color of the rounded icon badge.</summary>
    public string AccentColorHex { get; }

    /// <summary>Gets the optional local file path of a cached favicon or picked photo.</summary>
    public string? IconPath { get; }

    /// <summary>Gets a value indicating whether a local icon image file exists and should be rendered.</summary>
    public bool HasIconImage { get; }

    /// <summary>Gets a value indicating whether the Material glyph badge should be rendered.</summary>
    public bool ShowsGlyphBadge => !HasIconImage;

    /// <summary>Gets the screen-reader description.</summary>
    public string AccessibleName { get; }

    /// <summary>Gets the command executed when the user taps the icon.</summary>
    public IAsyncRelayCommand OpenCommand { get; }
}
