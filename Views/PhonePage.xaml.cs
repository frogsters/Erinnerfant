using System.ComponentModel;
using Erinnerfant.Services.Phone;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Phone page of the bottom navigation with the dialpad and the phonebook (issue #97); it works in the kiosk mode too.
/// </summary>
public partial class PhonePage : ContentPage
{
    private readonly PhoneViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonePage"/> class.
    /// </summary>
    public PhonePage(PhoneViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _viewModel.Dialpad.PropertyChanged += OnDialpadPropertyChanged;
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
    /// Shares the height by priority, so the dialled number stays fully visible at every text size (issue #144).
    /// </summary>
    private void OnDialpadSizeChanged(object? sender, EventArgs e) => ApplyDialpadLayout();

    private void OnDialpadPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DialpadViewModel.DisplayNumber) or nameof(DialpadViewModel.HasNumber))
        {
            ApplyNumberFit();
        }
    }

    private void ApplyDialpadLayout()
    {
        var height = DialpadGrid.Height;
        if (height <= 0)
        {
            return;
        }

        var layout = DialpadLayoutMetrics.Calculate(height, DialpadGrid.RowSpacing, GetNumberFontSize());

        SetIfChanged(NumberRow, layout.NumberRowHeight);
        foreach (var key in KeypadGrid.Children.OfType<Button>())
        {
            if (Math.Abs(key.HeightRequest - layout.KeyHeight) > 0.5)
            {
                key.HeightRequest = layout.KeyHeight;
            }
        }

        if (Math.Abs(KeypadGrid.RowSpacing - layout.KeySpacing) > 0.5)
        {
            KeypadGrid.RowSpacing = layout.KeySpacing;
            KeypadGrid.ColumnSpacing = layout.KeySpacing;
        }

        var canOpenContacts = _viewModel.CanOpenContacts;
        AllContactsButton.IsVisible = canOpenContacts && layout.ShowAllContacts;
        AllContactsIconButton.IsVisible = canOpenContacts && layout.ShowAllContactsIcon;
        ApplyNumberFit();
    }

    private static void SetIfChanged(VisualElement element, double height)
    {
        if (Math.Abs(element.HeightRequest - height) > 0.5)
        {
            element.HeightRequest = height;
            element.MinimumHeightRequest = height;
        }
    }

    /// <summary>Keeps a long number on one line by shrinking it, and cuts off its start only if that is not enough.</summary>
    private void ApplyNumberFit()
    {
        var width = NumberRow.Width > 0 ? NumberRow.Width : DialpadGrid.Width;
        var fit = DialpadNumberFit.Fit(_viewModel.Dialpad.DisplayNumber, width, GetNumberFontSize());
        if (Math.Abs(NumberLabel.FontSize - fit.FontSize) > 0.5)
        {
            NumberLabel.FontSize = fit.FontSize;
        }

        var mode = fit.TruncateStart ? LineBreakMode.HeadTruncation : LineBreakMode.NoWrap;
        if (NumberLabel.LineBreakMode != mode)
        {
            NumberLabel.LineBreakMode = mode;
        }
    }

    private static double GetNumberFontSize() =>
        Application.Current?.Resources.TryGetValue("FontSizeHeadline", out var value) == true && value is double size ? size : 30;
}
