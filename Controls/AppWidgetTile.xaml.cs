using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// Quick-launch app tile of the start page and the app drawer: icon and name; a tap starts the app (issue #38). The icon
/// is sized from the width of the column the tile sits in, like the contact avatars, so that five tiles per row still fit
/// side by side without clipping (issue #41).
/// </summary>
/// <remarks>
/// A new tile starts with the size the last tile had instead of the markup default, and the size is only written again when
/// it really changes, so tiles created on a reload do not jump once they are laid out (issue #54).
/// </remarks>
public partial class AppWidgetTile : ContentView
{
    // Decision: shared by all app tiles, which sit in columns of one width on the start page and in the drawer.
    private static ContactTileSize? s_lastSize;

    private readonly ColumnTileSizeTracker _size;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppWidgetTile"/> class.
    /// </summary>
    public AppWidgetTile()
    {
        InitializeComponent();
        _size = new ColumnTileSizeTracker(s_lastSize);
        if (s_lastSize is { } last)
        {
            Apply(last);
        }

        SizeChanged += OnSizeChanged;
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (_size.TryUpdate(Width, out var size))
        {
            s_lastSize = size;
            Apply(size);
        }
    }

    private void Apply(ContactTileSize size)
    {
        IconArea.WidthRequest = size.AvatarSize;
        IconArea.HeightRequest = size.AvatarSize;
    }
}
