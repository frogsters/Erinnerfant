using System.Windows.Input;

namespace Erinnerfant.Controls;

/// <summary>
/// Bottom-anchored sheet with drag handle, swipe-down close and a visible "Schließen" button (docs/DESIGN.md, issue #134).
/// </summary>
public partial class BottomSheetView : ContentView
{
    /// <summary>Backing store for <see cref="SheetContent"/>.</summary>
    public static readonly BindableProperty SheetContentProperty = BindableProperty.Create(
        nameof(SheetContent), typeof(View), typeof(BottomSheetView), propertyChanged: OnSheetContentChanged);

    /// <summary>Backing store for <see cref="CloseCommand"/>.</summary>
    public static readonly BindableProperty CloseCommandProperty = BindableProperty.Create(
        nameof(CloseCommand), typeof(ICommand), typeof(BottomSheetView));

    /// <summary>Initializes a new instance of the <see cref="BottomSheetView"/> class.</summary>
    public BottomSheetView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the inner content shown inside the sheet.</summary>
    public View? SheetContent
    {
        get => (View?)GetValue(SheetContentProperty);
        set => SetValue(SheetContentProperty, value);
    }

    /// <summary>Gets or sets the command invoked when the sheet is closed via button or swipe down.</summary>
    public ICommand? CloseCommand
    {
        get => (ICommand?)GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    private static void OnSheetContentChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var sheet = (BottomSheetView)bindable;
        sheet.SheetHost.Children.Clear();
        if (newValue is View content)
        {
            sheet.SheetHost.Children.Add(content);
        }
    }
}
