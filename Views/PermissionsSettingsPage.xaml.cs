using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Central overview of all Android permissions and system roles of Erinnerfant (admin tier, issue #124). The statuses are
/// read again whenever the page appears and when the app resumes, e.g. after returning from the Android system settings.
/// </summary>
public partial class PermissionsSettingsPage : ContentPage
{
    private readonly PermissionsSettingsViewModel _viewModel;
    private Window? _window;

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionsSettingsPage"/> class.
    /// </summary>
    public PermissionsSettingsPage(PermissionsSettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    /// <inheritdoc />
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (!ReferenceEquals(_window, Window))
        {
            if (_window is not null)
            {
                _window.Resumed -= OnWindowResumed;
            }

            _window = Window;
            if (_window is not null)
            {
                _window.Resumed += OnWindowResumed;
            }
        }
    }

    private void OnWindowResumed(object? sender, EventArgs e) => Refresh();

    private void Refresh() => _viewModel.RefreshCommand.Execute(null);
}
