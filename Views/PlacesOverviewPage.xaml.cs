using System.ComponentModel;
using Erinnerfant.Controls;
using Erinnerfant.Services.Places;
using Erinnerfant.ViewModels;
using Mapsui;

namespace Erinnerfant.Views;

/// <summary>
/// The places overview with map and list (issue #77). The map itself is Mapsui, so its layers are built here from the
/// view model; everything else is bound.
/// </summary>
public partial class PlacesOverviewPage : ContentPage
{
    private readonly PlacesOverviewViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlacesOverviewPage"/> class.
    /// </summary>
    public PlacesOverviewPage(PlacesOverviewViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelChanged;
        Map.Info += OnMapInfo;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Menus.CloseAll();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.Menus.IsOpen)
        {
            _viewModel.Menus.CloseAll();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PlacesOverviewViewModel.MapRows):
                var old = Map.Map;
                Map.Map = PlacesMapFactory.Create(_viewModel.MapRows.Select(r => (r.Item, PlacesOverviewViewModel.UsesContrastColor(r))));
                old?.Dispose();
                ZoomToBounds();
                break;
            case nameof(PlacesOverviewViewModel.Focused):
                if (_viewModel.Focused?.Item.Position is { } position)
                {
                    PlacesMapFactory.ZoomTo(Map.Map, GeoBounds.Around([position], Math.Max(_viewModel.Focused.Item.RadiusMeters * 3, 250))!);
                }

                break;
        }
    }

    private void ZoomToBounds()
    {
        if (_viewModel.Bounds is { } bounds)
        {
            PlacesMapFactory.ZoomTo(Map.Map, bounds);
        }
    }

    private void OnMapInfo(object? sender, MapInfoEventArgs e)
    {
        var pins = Map.Map.Layers.Where(l => l.Name == PlacesMapFactory.PinLayerName);
        if (PlacesMapFactory.IdOf(e.GetMapInfo(pins).Feature) is { } id)
        {
            _viewModel.OpenPin(id);
        }
    }
}
