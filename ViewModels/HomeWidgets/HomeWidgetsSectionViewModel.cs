using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// Coordinates all configurable start-page widgets on <c>MainPage</c> (issue #149):
/// runs migration on first load, exposes visibility flags for classic sections, creates runtime view models
/// for dynamic widgets, arranges Small/Wide/Large rows according to <see cref="TextScale"/>, and manages
/// lazy refresh and <see cref="Activate"/>/<see cref="Deactivate"/> lifecycles.
/// </summary>
public sealed partial class HomeWidgetsSectionViewModel : ObservableObject
{
    private static readonly HashSet<string> ClassicSectionTypeKeys = new(StringComparer.Ordinal)
    {
        HomeWidgetTypes.ContactsFavorites,
        HomeWidgetTypes.PlacesMyPlaces,
        HomeWidgetTypes.ListsOpen,
        HomeWidgetTypes.AppointmentsUpcoming,
        HomeWidgetTypes.GalleriesRotatingPhotos,
        HomeWidgetTypes.AppsQuickLaunch,
        HomeWidgetTypes.GamesContinue
    };

    private readonly IHomeWidgetLayoutRepository _repository;
    private readonly IHomeWidgetMigrationService _migration;
    private readonly IHomeWidgetCatalog _catalog;
    private readonly ISettingsService _settings;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<HomeWidgetsSectionViewModel> _logger;
    private readonly List<HomeWidgetCardViewModel> _activeCards = new();
    private readonly List<HomeWidgetCardViewModel> _topCards = new();
    private readonly List<HomeWidgetCardViewModel> _bottomCards = new();
    private bool _isActive;

    [ObservableProperty]
    private bool hasTopWidgets;

    [ObservableProperty]
    private bool hasBottomWidgets;

    [ObservableProperty]
    private bool isContactsSectionEnabled = true;

    [ObservableProperty]
    private bool isAppsSectionEnabled = true;

    [ObservableProperty]
    private bool isContinueGameWidgetEnabled = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetsSectionViewModel"/> class.
    /// </summary>
    public HomeWidgetsSectionViewModel(
        IHomeWidgetLayoutRepository repository,
        IHomeWidgetMigrationService migration,
        IHomeWidgetCatalog catalog,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ILogger<HomeWidgetsSectionViewModel> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _migration = migration ?? throw new ArgumentNullException(nameof(migration));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _settings.Changed += (_, _) => _dispatcher.Post(RebuildRows);
        _repository.LayoutChanged += (_, _) => _dispatcher.Post(() => _ = LoadAsync());
    }

    /// <summary>Gets dynamic widget rows rendered above the classic sections (for example kiosk icon shortcuts or clock).</summary>
    public ObservableCollection<HomeWidgetRowViewModel> TopRows { get; } = new();

    /// <summary>Gets dynamic widget rows rendered below the classic sections.</summary>
    public ObservableCollection<HomeWidgetRowViewModel> BottomRows { get; } = new();

    /// <summary>Loads the persisted widget layout, refreshes dynamic widgets lazily, and updates classic section toggles.</summary>
    public async Task LoadAsync(CancellationToken ct = default)
    {
        try
        {
            await _migration.EnsureMigratedAsync(ct).ConfigureAwait(false);
            var instances = await _repository.GetAllAsync(ct).ConfigureAwait(false);

            var contactsEnabled = false;
            var appsEnabled = false;
            var continueGameEnabled = false;
            var seenClassic = false;

            var top = new List<HomeWidgetCardViewModel>();
            var bottom = new List<HomeWidgetCardViewModel>();

            foreach (var instance in instances)
            {
                if (instance.TypeKey == HomeWidgetTypes.ContactsFavorites)
                {
                    contactsEnabled |= instance.IsVisible;
                    if (instance.IsVisible)
                    {
                        seenClassic = true;
                    }

                    continue;
                }

                if (instance.TypeKey == HomeWidgetTypes.AppsQuickLaunch)
                {
                    appsEnabled |= instance.IsVisible;
                    if (instance.IsVisible)
                    {
                        seenClassic = true;
                    }

                    continue;
                }

                if (instance.TypeKey == HomeWidgetTypes.GamesContinue)
                {
                    continueGameEnabled |= instance.IsVisible;
                    continue;
                }

                if (ClassicSectionTypeKeys.Contains(instance.TypeKey))
                {
                    if (instance.IsVisible)
                    {
                        seenClassic = true;
                    }

                    continue;
                }

                if (!instance.IsVisible)
                {
                    continue;
                }

                var provider = _catalog.FindProvider(instance.TypeKey);
                if (provider is null)
                {
                    // Unknown type key (for example from a newer version): keep stored, skip silently.
                    continue;
                }

                var availability = await provider.GetAvailabilityAsync(instance, ct).ConfigureAwait(false);
                if (availability != HomeWidgetAvailability.Available)
                {
                    continue;
                }

                if (provider.CreateViewModel(instance) is not HomeWidgetCardViewModel card)
                {
                    continue;
                }

                await card.RefreshAsync(ct).ConfigureAwait(false);
                if (!card.IsVisible)
                {
                    continue;
                }

                if (!seenClassic)
                {
                    top.Add(card);
                }
                else
                {
                    bottom.Add(card);
                }
            }

            _dispatcher.Post(() =>
            {
                DeactivateCards();
                _activeCards.Clear();
                _topCards.Clear();
                _bottomCards.Clear();

                _topCards.AddRange(top);
                _bottomCards.AddRange(bottom);
                _activeCards.AddRange(top);
                _activeCards.AddRange(bottom);

                IsContactsSectionEnabled = contactsEnabled;
                IsAppsSectionEnabled = appsEnabled;
                IsContinueGameWidgetEnabled = continueGameEnabled;

                RebuildRows();

                if (_isActive)
                {
                    ActivateCards();
                }
            });
        }
        catch (OperationCanceledException)
        {
            // Cancelled when leaving the start page.
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Loading start-page widgets failed");
        }
    }

    /// <summary>Starts widget timers while the start page is visible.</summary>
    public void Activate()
    {
        _isActive = true;
        ActivateCards();
    }

    /// <summary>Stops widget timers when leaving the start page.</summary>
    public void Deactivate()
    {
        _isActive = false;
        DeactivateCards();
    }

    private void ActivateCards()
    {
        foreach (var card in _activeCards)
        {
            card.Activate();
        }
    }

    private void DeactivateCards()
    {
        foreach (var card in _activeCards)
        {
            card.Deactivate();
        }
    }

    private void RebuildRows()
    {
        var scale = _settings.Current.TextScale;
        FillRows(TopRows, _topCards, scale);
        FillRows(BottomRows, _bottomCards, scale);
        HasTopWidgets = TopRows.Count > 0;
        HasBottomWidgets = BottomRows.Count > 0;
    }

    private static void FillRows(
        ObservableCollection<HomeWidgetRowViewModel> target,
        IReadOnlyList<HomeWidgetCardViewModel> cards,
        TextScale textScale)
    {
        target.Clear();
        foreach (var row in HomeWidgetRowLayout.Arrange(cards, c => c.Size, textScale))
        {
            target.Add(new HomeWidgetRowViewModel(row.First, row.Second));
        }
    }
}
