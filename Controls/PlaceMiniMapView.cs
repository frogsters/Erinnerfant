using Erinnerfant.Services.Places;
using Mapsui.UI.Maui;

namespace Erinnerfant.Controls;

/// <summary>
/// The small map of one place in a folded-out row of the places list (issue #77). The map is only created while the
/// row is open and released when it closes, so scrolling the list stays light.
/// </summary>
public sealed class PlaceMiniMapView : ContentView
{
    /// <summary>Identifies the <see cref="Item"/> property.</summary>
    public static readonly BindableProperty ItemProperty =
        BindableProperty.Create(nameof(Item), typeof(PlaceOverviewItem), typeof(PlaceMiniMapView), null, propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="IsActive"/> property.</summary>
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(PlaceMiniMapView), false, propertyChanged: OnChanged);

    /// <summary>Gets or sets the place shown.</summary>
    public PlaceOverviewItem? Item
    {
        get => (PlaceOverviewItem?)GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the map is shown, i.e. the row is open.</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((PlaceMiniMapView)bindable).Update();

    private void Update()
    {
        if (IsActive && Item is { Position: { } position } item)
        {
            if (Content is MapControl)
            {
                return;
            }

            var map = PlacesMapFactory.Create([(item, item.Kind == PlaceOverviewKind.Suggestion)]);
            PlacesMapFactory.ZoomTo(map, GeoBounds.Around([position], Math.Max(item.RadiusMeters * 3, 250))!);
            Content = new MapControl { Map = map };
            return;
        }

        if (Content is MapControl control)
        {
            control.Map?.Dispose();
            Content = null;
        }
    }
}
