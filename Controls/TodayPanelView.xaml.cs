namespace Erinnerfant.Controls;

/// <summary>
/// The Today panel of the start page (issues #53, #60): a full-width strip with the summary of today and the buttons
/// "Notiz" and "Tagebuch". The binding context is the <c>DashboardTodayCardViewModel</c>.
/// </summary>
public partial class TodayPanelView : ContentView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TodayPanelView"/> class.
    /// </summary>
    public TodayPanelView()
    {
        InitializeComponent();
    }
}
