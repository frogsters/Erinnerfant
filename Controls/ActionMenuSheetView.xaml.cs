namespace Erinnerfant.Controls;

/// <summary>
/// The shared action sheet over a page, bound to the page's <see cref="ViewModels.WidgetActionMenuViewModel"/> as binding
/// context. The start page keeps its own animated sheet.
/// </summary>
public partial class ActionMenuSheetView : ContentView
{
    /// <summary>Identifies the <see cref="CloseText"/> property.</summary>
    public static readonly BindableProperty CloseTextProperty =
        BindableProperty.Create(nameof(CloseText), typeof(string), typeof(ActionMenuSheetView), propertyChanged: OnCloseTextChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionMenuSheetView"/> class.
    /// </summary>
    public ActionMenuSheetView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the caption of the close button, e.g. "Abbrechen"; "Schließen" unless set.</summary>
    public string? CloseText
    {
        get => (string?)GetValue(CloseTextProperty);
        set => SetValue(CloseTextProperty, value);
    }

    private static void OnCloseTextChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (newValue is string { Length: > 0 } text)
        {
            ((ActionMenuSheetView)bindable).CloseButton.Text = text;
        }
    }
}
