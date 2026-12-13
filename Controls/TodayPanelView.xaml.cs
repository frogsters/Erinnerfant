namespace Erinnerfant.Controls;

/// <summary>
/// The Today panel of the start page (issues #53, #60): a full-width strip with the summary of today and the buttons
/// "Notiz" and "Tagebuch". The binding context is the <c>DashboardTodayCardViewModel</c>.
/// </summary>
public partial class TodayPanelView : ContentView
{
    /// <summary>Identifies the <see cref="StackActions"/> property.</summary>
    public static readonly BindableProperty StackActionsProperty =
        BindableProperty.Create(nameof(StackActions), typeof(bool), typeof(TodayPanelView), false, propertyChanged: OnStackActionsChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="TodayPanelView"/> class.
    /// </summary>
    public TodayPanelView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets whether the two buttons stand one beneath the other instead of side by side.</summary>
    public bool StackActions
    {
        get => (bool)GetValue(StackActionsProperty);
        set => SetValue(StackActionsProperty, value);
    }

    private static void OnStackActionsChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((TodayPanelView)bindable).ArrangeActions((bool)newValue);

    private void ArrangeActions(bool stacked)
    {
        if (stacked)
        {
            Actions.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
            Actions.RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)];
            DiaryButton.SetValue(Grid.ColumnProperty, 0);
            DiaryButton.SetValue(Grid.RowProperty, 1);
        }
        else
        {
            Actions.RowDefinitions = [];
            Actions.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)];
            DiaryButton.SetValue(Grid.RowProperty, 0);
            DiaryButton.SetValue(Grid.ColumnProperty, 1);
        }
    }
}
