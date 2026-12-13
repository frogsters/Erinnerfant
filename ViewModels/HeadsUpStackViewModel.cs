using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The stacked heads-up hints at the top of the start page (issue #29, variant B): the newest visible proactive cards,
/// each with only its own arrival time. Further cards stay in the diary feed.
/// </summary>
/// <remarks>Follows <see cref="ICardService"/> only between <see cref="Activate"/> and <see cref="Deactivate"/>.</remarks>
public sealed partial class HeadsUpStackViewModel : ViewModelBase
{
    /// <summary>Most hints stacked on the start page; more would push the daily content out of sight.</summary>
    public const int MaxVisible = 3;

    private readonly ICardService _cards;
    private readonly IPhoneCallLauncher _phone;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly WidgetActionMenuViewModel _menus;
    private int _refreshVersion;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMore), nameof(MoreText))]
    private int hiddenCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="HeadsUpStackViewModel"/> class.
    /// </summary>
    public HeadsUpStackViewModel(
        ICardService cards,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        WidgetActionMenuViewModel menus,
        ILogger<HeadsUpStackViewModel> logger)
        : base(logger)
    {
        _cards = cards;
        _phone = phone;
        _navigation = navigation;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        _menus = menus;
    }

    /// <summary>Raised after hints appeared or the last one disappeared.</summary>
    public event EventHandler<bool>? HasNoticesChanged;

    /// <summary>Gets the stacked hints, newest first.</summary>
    public ObservableCollection<HeadsUpNoticeViewModel> Notices { get; } = new();

    /// <summary>Gets a value indicating whether any hint is shown.</summary>
    public bool HasNotices => Notices.Count > 0;

    /// <summary>Gets a value indicating whether more hints wait in the diary.</summary>
    public bool HasMore => HiddenCount > 0;

    /// <summary>Gets the link text to the further hints.</summary>
    public string MoreText => HiddenCount == 1
        ? AppResources.HeadsUpMoreOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.HeadsUpMoreFormat, HiddenCount);

    /// <summary>Starts following card changes while the start page is shown.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _cards.CardsChanged += OnCardsChanged;
    }

    /// <summary>Stops following card changes.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _cards.CardsChanged -= OnCardsChanged;
    }

    /// <summary>Loads the visible cards.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(RefreshAsync);

    /// <summary>Opens the diary with the full card feed.</summary>
    [RelayCommand]
    private Task OpenAllAsync() => _navigation.GoToAsync(Routes.Diary);

    private void OnCardsChanged(object? sender, EventArgs e) => _dispatcher.Post(async () =>
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Refreshing the start page hints failed");
        }
    });

    private async Task RefreshAsync()
    {
        // Only the latest of overlapping refreshes is shown.
        var version = Interlocked.Increment(ref _refreshVersion);
        var cards = await _cards.GetVisibleCardsAsync();
        if (version == Volatile.Read(ref _refreshVersion))
        {
            Show(cards);
        }
    }

    private void Show(IReadOnlyList<ProactiveCard> cards)
    {
        var newest = cards.OrderByDescending(c => c.CreatedAtUtc).Take(MaxVisible).ToList();
        HiddenCount = cards.Count - newest.Count;
        if (Notices.Select(n => (n.Card.Id, n.Card.Card.UpdatedAtUtc)).SequenceEqual(newest.Select(c => (c.Id, c.UpdatedAtUtc))))
        {
            return;
        }

        var hadNotices = HasNotices;
        _menus.CloseAll();

        // Unchanged hints keep their instances, so only new hints slide in and the others stay put (issue #54).
        var shown = Notices.ToDictionary(n => (n.Card.Id, n.Card.Card.UpdatedAtUtc));
        var desired = newest
            .Select(card => shown.GetValueOrDefault((card.Id, card.UpdatedAtUtc)) ?? new HeadsUpNoticeViewModel(
                card,
                NoticeArrivalFormatter.Format(card.CreatedAtUtc, _timeProvider),
                RunPrimaryAsync,
                id => RunSafeAsync(() => _cards.ParkAsync(id)),
                id => RunSafeAsync(() => _cards.DismissAsync(id)),
                _menus))
            .ToList();
        DashboardCollectionReconciler.Reconcile(Notices, desired);

        OnPropertyChanged(nameof(HasNotices));
        if (hadNotices != HasNotices)
        {
            HasNoticesChanged?.Invoke(this, HasNotices);
        }
    }

    private Task RunPrimaryAsync(ProactiveCardViewModel card) => RunSafeAsync(() =>
        ProactiveCardPrimaryAction.RunAsync(card.Card, _cards, _phone, _navigation, () =>
        {
            Notices.FirstOrDefault(n => n.Card.Id == card.Id)?.OpenMenu();
            return Task.CompletedTask;
        }));
}
