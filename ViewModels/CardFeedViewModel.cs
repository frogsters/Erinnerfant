using System.Globalization;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The proactive card feed of the tasks tab (issues #24, #71): the visible cards in chronological order, refreshed when
/// cards change but never while the user scrolls (<see cref="CardFeedBuffer"/>).
/// </summary>
/// <remarks>
/// Follows the singleton <see cref="ICardService"/> only between <see cref="Activate"/> and <see cref="Deactivate"/>,
/// so a page that is no longer shown is never kept alive by the service's event.
/// </remarks>
public sealed partial class CardFeedViewModel : ViewModelBase
{
    /// <summary>How long the "Rückgängig" bar stays after a swipe (issue #152).</summary>
    public static readonly TimeSpan UndoDuration = TimeSpan.FromSeconds(7);

    private readonly ICardService _cards;
    private readonly ICardAlertCoordinator _alerts;
    private readonly IPhoneCallLauncher _phone;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly CardFeedBuffer _buffer;
    private readonly TimeProvider _time;
    private readonly object _undoLock = new();
    private int _refreshVersion;
    private bool _isActive;
    private ITimer? _undoTimer;
    private (Guid CardId, TaskSwipeAction Action)? _undo;
    private int _undoVersion;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardFeedViewModel"/> class.
    /// </summary>
    public CardFeedViewModel(
        ICardService cards,
        ICardAlertCoordinator alerts,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<CardFeedViewModel> logger)
        : base(logger)
    {
        _cards = cards;
        _alerts = alerts;
        _phone = phone;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _time = timeProvider;
        _buffer = new CardFeedBuffer(timeProvider, dispatcher.Post);
        _buffer.Flushed += (_, cards) => Show(cards);
        _buffer.ScrollingChanged += (_, isScrolling) => _ = _alerts.SetFeedScrollingAsync(isScrolling);
    }

    /// <summary>Gets the shown cards, oldest first.</summary>
    public ObservableCollection<ProactiveCardViewModel> Cards { get; } = new();

    /// <summary>Gets a value indicating whether any card is shown.</summary>
    public bool HasCards => Cards.Count > 0;

    /// <summary>Gets a value indicating whether the "Rückgängig" bar is shown after a swipe (issue #152).</summary>
    public bool IsUndoVisible => _undo is not null;

    /// <summary>Gets the text of the "Rückgängig" bar, e.g. "Ausgeblendet: Anna Huber".</summary>
    public string UndoText { get; private set; } = string.Empty;

    /// <summary>Starts following card changes, e.g. while the tasks tab is shown.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _cards.CardsChanged += OnCardsChanged;
    }

    /// <summary>Stops following card changes; a scroll in progress counts as finished.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _cards.CardsChanged -= OnCardsChanged;
        if (_buffer.IsScrolling)
        {
            _ = _alerts.SetFeedScrollingAsync(false);
        }
    }

    /// <summary>The user scrolled the page holding the feed.</summary>
    public void NotifyScrolled() => _buffer.NotifyScrolled();

    /// <summary>Loads the visible cards.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(RefreshAsync);

    private void OnCardsChanged(object? sender, EventArgs e) => _dispatcher.Post(async () =>
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Refreshing the card feed failed");
        }
    });

    private async Task RefreshAsync()
    {
        // Only the latest of overlapping refreshes is shown.
        var version = Interlocked.Increment(ref _refreshVersion);
        var cards = await _cards.GetVisibleCardsAsync();
        if (version == Volatile.Read(ref _refreshVersion))
        {
            _buffer.Submit(cards);
        }
    }

    private void Show(IReadOnlyList<ProactiveCard> cards)
    {
        if (Cards.Select(c => (c.Id, c.Card.UpdatedAtUtc)).SequenceEqual(cards.Select(c => (c.Id, c.UpdatedAtUtc))))
        {
            return;
        }

        Cards.Clear();
        foreach (var card in cards)
        {
            Cards.Add(new ProactiveCardViewModel(card, RunPrimaryAsync, ShowActionsAsync, SwipeAsync));
        }

        OnPropertyChanged(nameof(HasCards));
    }

    private Task RunPrimaryAsync(ProactiveCardViewModel card) => RunSafeAsync(() =>
        ProactiveCardPrimaryAction.RunAsync(
            card.Card,
            _cards,
            _phone,
            _navigation,
            () => card.HasSecondaryActions ? ChooseActionAsync(card) : Task.CompletedTask));

    /// <summary>
    /// A swipe on a card (issue #152): to the left hides it, to the right parks it, each only if the card offers that
    /// action. The action runs at once and the "Rückgängig" bar offers to restore the card for <see cref="UndoDuration"/>.
    /// </summary>
    private Task SwipeAsync(ProactiveCardViewModel card, TaskSwipeAction action) => RunSafeAsync(async () =>
    {
        switch (action)
        {
            case TaskSwipeAction.Dismiss:
                await _cards.DismissAsync(card.Id);
                break;
            case TaskSwipeAction.Later:
                await _cards.ParkAsync(card.Id);
                break;
            default:
                return;
        }

        Logger.LogInformation("Card {CardId} swiped: {Action}", card.Id, action);
        ShowUndo(card.Id, card.Title, action);
    });

    private void ShowUndo(Guid cardId, string title, TaskSwipeAction action)
    {
        lock (_undoLock)
        {
            _undoTimer?.Dispose();
            _undo = (cardId, action);
            var version = ++_undoVersion;
            _undoTimer = _time.CreateTimer(_ => _dispatcher.Post(() => HideUndo(version)), null, UndoDuration, Timeout.InfiniteTimeSpan);
        }

        var format = action == TaskSwipeAction.Dismiss ? AppResources.TasksUndoDismissedFormat : AppResources.TasksUndoLaterFormat;
        UndoText = string.Format(CultureInfo.CurrentCulture, format, title);
        NotifyUndo();
    }

    private void HideUndo(int? version = null)
    {
        lock (_undoLock)
        {
            if (version is { } v && v != _undoVersion)
            {
                return;
            }

            _undoTimer?.Dispose();
            _undoTimer = null;
            _undo = null;
        }

        NotifyUndo();
    }

    private void NotifyUndo()
    {
        OnPropertyChanged(nameof(IsUndoVisible));
        OnPropertyChanged(nameof(UndoText));
    }

    /// <summary>Restores the card of the last swipe and hides the "Rückgängig" bar.</summary>
    [RelayCommand]
    private Task UndoAsync() => RunSafeAsync(async () =>
    {
        (Guid CardId, TaskSwipeAction Action)? undo;
        lock (_undoLock)
        {
            undo = _undo;
        }

        HideUndo();
        if (undo is { } u)
        {
            var restored = await _cards.RestoreAsync(u.CardId);
            Logger.LogInformation("Undo of {Action} on card {CardId}: restored {Restored}", u.Action, u.CardId, restored);
        }
    });

    /// <summary>Hides the "Rückgängig" bar, e.g. when the page is left; the swipe itself stays.</summary>
    public void DismissUndo() => HideUndo();

    private Task ShowActionsAsync(ProactiveCardViewModel card) => RunSafeAsync(() => ChooseActionAsync(card));

    private async Task ChooseActionAsync(ProactiveCardViewModel card)
    {
        var offered = card.Card.SecondaryActions;
        var actions = new List<(string Title, Func<Task> Run)>();
        if (offered.HasFlag(ProactiveCardSecondaryActions.Info))
        {
            actions.Add((AppResources.CardActionInfo, () => _dialogs.AlertAsync(card.Title, card.Card.DetailText ?? card.ShortText, AppResources.CommonClose)));
        }

        if (offered.HasFlag(ProactiveCardSecondaryActions.Later))
        {
            actions.Add((AppResources.CardActionLater, () => _cards.ParkAsync(card.Id)));
        }

        if (offered.HasFlag(ProactiveCardSecondaryActions.Dismiss))
        {
            actions.Add((AppResources.CardActionDismiss, () => _cards.DismissAsync(card.Id)));
        }

        if (actions.Count == 0)
        {
            return;
        }

        var choice = await _dialogs.ChooseAsync(card.Title, AppResources.CommonCancel, actions.Select(a => a.Title).ToList());
        var chosen = actions.FirstOrDefault(a => a.Title == choice);
        if (chosen.Run is not null)
        {
            await chosen.Run();
        }
    }
}
