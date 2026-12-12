using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// Compact contact of the grid layout on the start page: a round photo or initials avatar with the name beneath (issue #29).
/// The avatar and the three-dot badge are sized from the width of the column the tile sits in, so that five contacts
/// per row still fit side by side without clipping (issue #41).
/// </summary>
public partial class ContactWidgetTile : ContentView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContactWidgetTile"/> class.
    /// </summary>
    public ContactWidgetTile()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        var size = ContactTileMetrics.ForColumnWidth(Width);
        AvatarBorder.WidthRequest = size.AvatarSize;
        AvatarBorder.HeightRequest = size.AvatarSize;
        AvatarArea.WidthRequest = size.AreaWidth;
        AvatarArea.HeightRequest = size.AvatarSize;
        MoreButton.Scale = size.BadgeScale;
    }
}
