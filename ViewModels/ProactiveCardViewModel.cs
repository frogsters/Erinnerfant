using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One proactive card of the feed (issue #24): a round photo, initials or type icon on the left, a bold title and a
/// two-line text on the right. A tap runs the main action, a long press or the three-dot button the secondary ones.
/// </summary>
public sealed partial class ProactiveCardViewModel
{
    private readonly Func<ProactiveCardViewModel, Task> _runPrimary;
    private readonly Func<ProactiveCardViewModel, Task> _showActions;
    private readonly Func<ProactiveCardViewModel, TaskSwipeAction, Task>? _swipe;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveCardViewModel"/> class.
    /// </summary>
    /// <param name="card">The card data.</param>
    /// <param name="runPrimary">Runs the main action of the card.</param>
    /// <param name="showActions">Offers the secondary actions of the card.</param>
    /// <param name="swipe">Runs the action of a finished swipe (issue #152); without it the card cannot be swiped.</param>
    public ProactiveCardViewModel(
        ProactiveCard card,
        Func<ProactiveCardViewModel, Task> runPrimary,
        Func<ProactiveCardViewModel, Task> showActions,
        Func<ProactiveCardViewModel, TaskSwipeAction, Task>? swipe = null)
    {
        ArgumentNullException.ThrowIfNull(card);
        Card = card;
        _runPrimary = runPrimary;
        _showActions = showActions;
        _swipe = swipe;
    }

    /// <summary>Gets the card data.</summary>
    public ProactiveCard Card { get; }

    /// <summary>Gets the card's id.</summary>
    public Guid Id => Card.Id;

    /// <summary>Gets the bold one-line title.</summary>
    public string Title => Card.Title;

    /// <summary>Gets the short text, shown in at most two lines.</summary>
    public string ShortText => Card.ShortText;

    /// <summary>Gets the path or URI of the photo, or <c>null</c>.</summary>
    public string? AvatarPath => Card.AvatarPath;

    /// <summary>Gets a value indicating whether a photo is shown on the left.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(Card.AvatarPath);

    /// <summary>Gets a value indicating whether the card shows a person, whose initials stand in for a missing photo.</summary>
    public bool ShowsInitials => Card.CardType == ProactiveCardType.ContactReminder && !string.IsNullOrEmpty(Initials);

    /// <summary>Gets a value indicating whether the type icon is shown on the left.</summary>
    public bool ShowsIcon => !ShowsInitials;

    /// <summary>Gets up to two initials of the title, e.g. "AH" for "Anna Huber".</summary>
    public string Initials => GetInitials(Card.Title);

    /// <summary>Gets the icon glyph: the card's own or the default of its type.</summary>
    public string IconGlyph => string.IsNullOrEmpty(Card.IconGlyph) ? GetDefaultIcon(Card.CardType) : Card.IconGlyph;

    /// <summary>Gets the color accent of the icon.</summary>
    public ProactiveCardAccent Accent => Card.Accent;

    /// <summary>Gets a value indicating whether the icon uses the calm secondary color.</summary>
    public bool IsCalmAccent => Card.Accent == ProactiveCardAccent.Calm;

    /// <summary>Gets a value indicating whether the icon uses the danger color of urgent hints.</summary>
    public bool IsAlertAccent => Card.Accent == ProactiveCardAccent.Alert;

    /// <summary>Gets a value indicating whether secondary actions exist; otherwise the three-dot button is hidden.</summary>
    public bool HasSecondaryActions => Card.SecondaryActions != ProactiveCardSecondaryActions.None;

    /// <summary>Gets the actions the card offers besides its main action; decides which swipe directions work.</summary>
    public ProactiveCardSecondaryActions OfferedActions => Card.SecondaryActions;

    /// <summary>Gets a value indicating whether the card can be swiped in at least one direction.</summary>
    public bool CanSwipe => _swipe is not null
        && (Card.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Dismiss)
            || Card.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Later));

    /// <summary>Gets the secondary actions command, or <c>null</c> without secondary actions so the three-dot button hides.</summary>
    public ICommand? SecondaryCommand => HasSecondaryActions ? ShowActionsCommand : null;

    /// <summary>Gets the text screen readers announce for the three-dot button, e.g. "Weitere Aktionen für Anna Huber".</summary>
    public string MoreActionsDescription => string.Format(CultureInfo.CurrentCulture, AppResources.DashboardMoreActionsFormat, Title);

    /// <summary>Gets the text read by screen readers for the whole card.</summary>
    public string AccessibleText => string.Format(CultureInfo.CurrentCulture, AppResources.CardAccessibleFormat, Title, ShortText);

    /// <summary>Gets the screen reader hint saying what a tap does.</summary>
    public string AccessibleHint => Card.PrimaryAction switch
    {
        ProactiveCardAction.Call => string.Format(CultureInfo.CurrentCulture, AppResources.CardCallHintFormat, Title),
        ProactiveCardAction.Navigate or ProactiveCardAction.OpenList or ProactiveCardAction.OpenPage => AppResources.CardOpenHint,
        _ => AppResources.CardActionsHint
    };

    /// <summary>Gets the default icon of a card type.</summary>
    public static string GetDefaultIcon(ProactiveCardType cardType) => cardType switch
    {
        ProactiveCardType.ContactReminder => Icons.Call,
        ProactiveCardType.Appointment => Icons.Appointments,
        ProactiveCardType.Movement => Icons.Walk,
        ProactiveCardType.QuizInvitation => Icons.Quiz,
        ProactiveCardType.OpenGame => Icons.PlayCircle,
        _ => Icons.Notifications
    };

    /// <summary>Gets up to two upper-case initials of the first and the last word of <paramref name="name"/>.</summary>
    public static string GetInitials(string? name)
    {
        var words = (name ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(w => char.IsLetterOrDigit(w[0]))
            .ToArray();
        return words.Length switch
        {
            0 => string.Empty,
            1 => char.ToUpper(words[0][0], CultureInfo.CurrentCulture).ToString(),
            _ => string.Concat(char.ToUpper(words[0][0], CultureInfo.CurrentCulture), char.ToUpper(words[^1][0], CultureInfo.CurrentCulture))
        };
    }

    /// <summary>Main action, run on tap.</summary>
    [RelayCommand]
    private Task RunPrimaryAsync() => _runPrimary(this);

    /// <summary>Swipe to the left: hides the card, if it offers "Ausblenden".</summary>
    [RelayCommand]
    private Task SwipeLeftAsync() => SwipeAsync(TaskSwipeAction.Dismiss);

    /// <summary>Swipe to the right: parks the card, if it offers "Später erinnern".</summary>
    [RelayCommand]
    private Task SwipeRightAsync() => SwipeAsync(TaskSwipeAction.Later);

    private Task SwipeAsync(TaskSwipeAction action)
    {
        var flag = action == TaskSwipeAction.Dismiss ? ProactiveCardSecondaryActions.Dismiss : ProactiveCardSecondaryActions.Later;
        return _swipe is not null && Card.SecondaryActions.HasFlag(flag) ? _swipe(this, action) : Task.CompletedTask;
    }

    /// <summary>Secondary actions of the long press and the three-dot button.</summary>
    [RelayCommand]
    private Task ShowActionsAsync() => _showActions(this);
}
