using System.ComponentModel;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The games menu with an illustrated tile per game. The tiles sit two per row, or one wide row per game for large
/// text (issue #41); the columns and rows of the grid follow the view model.
/// </summary>
public partial class GamesPage : ContentPage
{
    private readonly GamesViewModel _viewModel;
    private bool _isSubscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="GamesPage"/> class.
    /// </summary>
    public GamesPage(GamesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_isSubscribed)
        {
            _isSubscribed = true;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        _viewModel.Activate();
        ApplyTileGrid();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        if (_isSubscribed)
        {
            _isSubscribed = false;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        base.OnDisappearing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GamesViewModel.TileColumns) or nameof(GamesViewModel.TileRows))
        {
            ApplyTileGrid();
        }
    }

    /// <summary>Gives the tile grid as many equal columns and auto-sized rows as the current text size needs.</summary>
    private void ApplyTileGrid()
    {
        var columns = new ColumnDefinitionCollection();
        for (var column = 0; column < Math.Max(1, _viewModel.TileColumns); column++)
        {
            columns.Add(new ColumnDefinition(GridLength.Star));
        }

        var rows = new RowDefinitionCollection();
        for (var row = 0; row < Math.Max(1, _viewModel.TileRows); row++)
        {
            rows.Add(new RowDefinition(GridLength.Auto));
        }

        GameTiles.ColumnDefinitions = columns;
        GameTiles.RowDefinitions = rows;
    }
}
