using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// Quick-launch app tile of the start page and the app drawer: icon and name; a tap starts the app (issue #38). The icon
/// is sized from the width of the column the tile sits in, like the contact avatars, so that five tiles per row still fit
/// side by side without clipping (issue #41).
/// </summary>
public partial class AppWidgetTile : ContentView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppWidgetTile"/> class.
    /// </summary>
    public AppWidgetTile()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        var size = ContactTileMetrics.ForColumnWidth(Width).AvatarSize;
        IconArea.WidthRequest = size;
        IconArea.HeightRequest = size;
    }
}
