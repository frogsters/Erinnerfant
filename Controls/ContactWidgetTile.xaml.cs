using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// Compact contact of the grid layout on the start page: a round photo or initials avatar with the name beneath (issue #29).
/// The avatar and the three-dot badge are sized from the width of the column the tile sits in, so that five contacts
/// per row still fit side by side without clipping (issue #41).
/// </summary>
/// <remarks>
/// A new tile starts with the size the last tile had instead of the markup default, and the size is only written again when
/// it really changes, so tiles created on a reload do not jump once they are laid out (issue #54).
/// </remarks>
public partial class ContactWidgetTile : ContentView
{
    // Decision: shared by all contact tiles; the tiles of the start page sit in columns of one width, so a new tile is
    // almost always right with the last size and snaps only once when the text size changes the columns.
    private static ContactTileSize? s_lastSize;

    private readonly ColumnTileSizeTracker _size;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactWidgetTile"/> class.
    /// </summary>
    public ContactWidgetTile()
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
        AvatarBorder.WidthRequest = size.AvatarSize;
        AvatarBorder.HeightRequest = size.AvatarSize;
        AvatarArea.WidthRequest = size.AreaWidth;
        AvatarArea.HeightRequest = size.AvatarSize;
        MoreButton.Scale = size.BadgeScale;
    }
}
