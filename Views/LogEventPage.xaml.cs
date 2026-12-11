using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for logging what was important today.
/// </summary>
public partial class LogEventPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LogEventPage"/> class.
    /// </summary>
    public LogEventPage(LogEventViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is LogEventViewModel vm)
        {
            vm.Voice.RefreshAvailability();
        }
    }
}
