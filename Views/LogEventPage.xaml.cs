using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

public partial class LogEventPage : ContentPage
{
    public LogEventPage(LogEventViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
