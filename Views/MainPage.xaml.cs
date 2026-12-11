using System.ComponentModel;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Start page: greeting, the action to log what happened, the red help button and the diary timeline of one
/// day at a time.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        // The page lives as long as the shell, so the subscription does not outlive it.
        viewModel.EmergencyHelp.PropertyChanged += OnEmergencyHelpChanged;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is MainViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <summary>Reads the countdown start and the confirmation aloud, as they appear without the senior moving focus.</summary>
    private void OnEmergencyHelpChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not EmergencyHelpViewModel help)
        {
            return;
        }

        var announcement = e.PropertyName switch
        {
            nameof(EmergencyHelpViewModel.State) when help.IsCountingDown => help.CountdownText,
            nameof(EmergencyHelpViewModel.ConfirmationText) => help.ConfirmationText,
            _ => null
        };

        if (!string.IsNullOrEmpty(announcement))
        {
            SemanticScreenReader.Default.Announce(announcement);
        }
    }
}
