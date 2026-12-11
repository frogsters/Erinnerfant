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
/// The proactive card feed on top of the diary (issue #24): the visible cards in chronological order, refreshed when
/// cards change but never while the user scrolls (<see cref="CardFeedBuffer"/>).
/// </summary>
/// <remarks>
/// Follows the singleton <see cref="ICardService"/> only between <see cref="Activate"/> and <see cref="Deactivate"/>,
/// so a page that is no longer shown is never kept alive by the service's event.
/// </remarks>
public sealed partial class CardFeedViewModel : ViewModelBase
{
    private readonly ICardService _cards;
    private readonly ICardAlertCoordinator _alerts;
    private readonly IPhoneCallLauncher _phone;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly CardFeedBuffer _buffer;
    private int _refreshVersion;
    private bool _isActive;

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
        _buffer = new CardFeedBuffer(timeProvider, dispatcher.Post);
        _buffer.Flushed += (_, cards) => Show(cards);
        _buffer.ScrollingChanged += (_, isScrolling) => _ = _alerts.SetFeedScrollingAsync(isScrolling);
    }

    /// <summary>Gets the shown cards, oldest first.</summary>
    public ObservableCollection<ProactiveCardViewModel> Cards { get; } = new();

    /// <summary>Gets a value indicating whether any card is shown.</summary>
    public bool HasCards => Cards.Count > 0;

    /// <summary>Starts following card changes, e.g. while the diary is shown.</summary>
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
            Cards.Add(new ProactiveCardViewModel(card, RunPrimaryAsync, ShowActionsAsync));
        }

        OnPropertyChanged(nameof(HasCards));
    }

    private Task RunPrimaryAsync(ProactiveCardViewModel card) => RunSafeAsync(async () =>
    {
        var payload = card.Card.PrimaryActionPayload;
        switch (card.Card.PrimaryAction)
        {
            case ProactiveCardAction.Call when !string.IsNullOrWhiteSpace(payload):
                // Calling fulfills the reminder; a failed start keeps the card.
                if (await _phone.CallAsync(payload))
                {
                    await _cards.CompleteAsync(card.Id);
                }

                break;
            case ProactiveCardAction.Navigate when !string.IsNullOrWhiteSpace(payload):
                await _navigation.GoToAsync(payload);
                break;
            default:
                if (card.HasSecondaryActions)
                {
                    await ChooseActionAsync(card);
                }

                break;
        }
    });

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
