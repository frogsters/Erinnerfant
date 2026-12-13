using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// One group of the admin settings (issue #74): its existing settings areas as rows of a One UI style card.
/// </summary>
public partial class SettingsGroupPage : ContentPage, IQueryAttributable
{
    private readonly SettingsGroupViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsGroupPage"/> class.
    /// </summary>
    public SettingsGroupPage(SettingsGroupViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.ApplyQuery(query);

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
