using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// User-facing news page listing articles from enabled DACH and custom RSS feeds (issue #120).
/// </summary>
public partial class NewsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NewsPage"/> class.
    /// </summary>
    public NewsPage(NewsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is NewsViewModel vm)
        {
            vm.LoadCommand.Execute(null);
        }
    }
}
