using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Sets or changes one alarm (issue #106).
/// </summary>
public partial class AlarmEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmEditPage"/> class.
    /// </summary>
    public AlarmEditPage(AlarmEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AlarmEditViewModel viewModel)
        {
            await viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
