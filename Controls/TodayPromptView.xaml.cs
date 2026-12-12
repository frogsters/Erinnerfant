namespace Erinnerfant.Controls;

/// <summary>
/// The invitation part of the Today card on the start page (issue #53): the daily changing question and the button
/// to note what was important today. The binding context is the <c>DashboardTodayCardViewModel</c>.
/// </summary>
public partial class TodayPromptView : ContentView
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TodayPromptView"/> class.
    /// </summary>
    public TodayPromptView()
    {
        InitializeComponent();
    }
}
