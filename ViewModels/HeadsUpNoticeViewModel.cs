using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One stacked hint on the start page (issue #29, variant B): the proactive card with only its own arrival time and the
/// secondary actions in the shared action sheet of the start page (issue #64).
/// </summary>
public sealed partial class HeadsUpNoticeViewModel : ActionMenuItemViewModel
{
    [ObservableProperty]
    private bool isDetailVisible;

    /// <summary>
    /// Initializes a new instance of the <see cref="HeadsUpNoticeViewModel"/> class.
    /// </summary>
    /// <param name="card">The card data.</param>
    /// <param name="arrivalText">When the card arrived, e.g. "Eingegangen 14:05".</param>
    /// <param name="runPrimary">Runs the main action of the card.</param>
    /// <param name="park">Hides the card for a few hours.</param>
    /// <param name="dismiss">Removes the card.</param>
    /// <param name="coordinator">Keeps only one menu open.</param>
    public HeadsUpNoticeViewModel(
        ProactiveCard card,
        string arrivalText,
        Func<ProactiveCardViewModel, Task> runPrimary,
        Func<Guid, Task> park,
        Func<Guid, Task> dismiss,
        WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        ArgumentNullException.ThrowIfNull(card);
        Card = new ProactiveCardViewModel(card, runPrimary, _ =>
        {
            OpenMenu();
            return Task.CompletedTask;
        });
        ArrivalText = arrivalText;

        var offered = card.SecondaryActions;
        var actions = new List<(string, string, Func<Task>)>();
        if (offered.HasFlag(ProactiveCardSecondaryActions.Info) && !string.IsNullOrWhiteSpace(card.DetailText))
        {
            actions.Add((AppResources.CardActionInfo, Icons.ReadMore, ToggleDetailAsync));
        }

        if (offered.HasFlag(ProactiveCardSecondaryActions.Later))
        {
            actions.Add((AppResources.CardActionLater, Icons.Snooze, () => park(card.Id)));
        }

        if (offered.HasFlag(ProactiveCardSecondaryActions.Dismiss))
        {
            actions.Add((AppResources.CardActionDismiss, Icons.Hide, () => dismiss(card.Id)));
        }

        SetMenuActions(actions);
    }

    /// <summary>Gets the card shown: photo, initials or icon, title and short text.</summary>
    public ProactiveCardViewModel Card { get; }

    /// <summary>Gets when the card arrived, e.g. "Eingegangen 14:05".</summary>
    public string ArrivalText { get; }

    /// <summary>Gets the full text, shown inline after "Mehr dazu".</summary>
    public string? DetailText => Card.Card.DetailText;

    /// <inheritdoc />
    public override string AccessibleName => Card.Title;

    /// <summary>Gets the text read by screen readers for the whole card, including its arrival time.</summary>
    public string AccessibleText => string.Join(". ", Card.AccessibleText, ArrivalText);

    private Task ToggleDetailAsync()
    {
        IsDetailVisible = !IsDetailVisible;
        return Task.CompletedTask;
    }
}
