using Erinnerfant.Services.Phone;

using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Phone page of the bottom navigation with the dialpad and the phonebook (issue #97); it works in the kiosk mode too.
/// </summary>
public partial class PhonePage : ContentPage
{
    /// <summary>Base value of <c>SpacingM</c> at normal text size; the current value tells the text size factor.</summary>
    private const double BaseSpacingM = 16;

    private readonly PhoneViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonePage"/> class.
    /// </summary>
    public PhonePage(PhoneViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activate();
        await _viewModel.LoadCommand.ExecuteAsync(null);
        ApplyDialpadLayout();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }

    /// <summary>
    /// Fits the keys to the height of the dialpad, so the number and the suggestions above them keep their room
    /// at every text size (issue #144).
    /// </summary>
    private void OnDialpadSizeChanged(object? sender, EventArgs e) => ApplyDialpadLayout();

    private void ApplyDialpadLayout()
    {
        var height = DialpadGrid.Height;
        if (height <= 0)
        {
            return;
        }

        var spacing = DialpadGrid.RowSpacing;
        var textScale = spacing > 0 ? spacing / BaseSpacingM : 1.0;
        var layout = DialpadLayoutMetrics.Calculate(height, spacing, textScale);

        if (Math.Abs(DialpadTop.MinimumHeightRequest - layout.TopMinimumHeight) > 0.5)
        {
            DialpadTop.MinimumHeightRequest = layout.TopMinimumHeight;
        }

        foreach (var key in DialpadGrid.Children.OfType<Grid>().SelectMany(g => g.Children).OfType<Button>())
        {
            if (Math.Abs(key.HeightRequest - layout.KeyHeight) > 0.5)
            {
                key.HeightRequest = layout.KeyHeight;
            }
        }
    }
}
