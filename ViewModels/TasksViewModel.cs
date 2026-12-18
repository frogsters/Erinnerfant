namespace Erinnerfant.ViewModels;

/// <summary>
/// The tasks page of the bottom navigation (issue #71): the summary with the progress of today above all open hint
/// cards, reachable at any time, also while the task bar of the start page is hidden.
/// </summary>
public sealed class TasksViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TasksViewModel"/> class.
    /// </summary>
    public TasksViewModel(DashboardTaskBarViewModel summary, CardFeedViewModel feed, DefaultDialerHintViewModel dialerHint)
    {
        Summary = summary;
        Feed = feed;
        DialerHint = dialerHint;
    }

    /// <summary>
    /// Gets the recommendation to make Erinnerfant the default phone app, so the callback tasks see the whole call log
    /// (issue #155).
    /// </summary>
    public DefaultDialerHintViewModel DialerHint { get; }

    /// <summary>Gets the number of open tasks and the progress of today.</summary>
    public DashboardTaskBarViewModel Summary { get; }

    /// <summary>Gets the open tasks as cards, oldest first.</summary>
    public CardFeedViewModel Feed { get; }

    /// <summary>Starts following card changes while the page is shown.</summary>
    public void Activate()
    {
        Summary.Activate();
        Feed.Activate();
        DialerHint.Refresh();
    }

    /// <summary>Stops following card changes when the page is left.</summary>
    public void Deactivate()
    {
        Summary.Deactivate();
        Feed.Deactivate();
    }

    /// <summary>Loads the summary and the cards; both handle their own errors.</summary>
    public Task LoadAsync() => Task.WhenAll(Summary.LoadCommand.ExecuteAsync(null), Feed.LoadCommand.ExecuteAsync(null));
}
