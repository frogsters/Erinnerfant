using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The task bar of the start page (issue #71): how many hint cards wait to be done, a thin progress line of the ones done
/// today, and a tap leading to the tasks page. Hidden while nothing is open; also the summary of the tasks page.
/// </summary>
/// <remarks>Follows <see cref="ICardService"/> only between <see cref="Activate"/> and <see cref="Deactivate"/>.</remarks>
public sealed partial class DashboardTaskBarViewModel : ViewModelBase
{
    private readonly ICardService _cards;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly ISettingsService _settings;
    private int _refreshVersion;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpenCount), nameof(DoneCount), nameof(TotalCount), nameof(Progress), nameof(IsVisible), nameof(HasNoOpenTasks), nameof(Text), nameof(BarText), nameof(ProgressText), nameof(AccessibleText))]
    private DashboardTaskProgress tasks = DashboardTaskProgress.Create(0, 0);

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardTaskBarViewModel"/> class.
    /// </summary>
    public DashboardTaskBarViewModel(
        ICardService cards,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ISettingsService settings,
        ILogger<DashboardTaskBarViewModel> logger)
        : base(logger)
    {
        _cards = cards;
        _navigation = navigation;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        _settings = settings;
    }

    /// <summary>Raised after the bar appeared or disappeared.</summary>
    public event EventHandler<bool>? VisibilityChanged;

    /// <summary>Gets the number of open tasks.</summary>
    public int OpenCount => Tasks.Open;

    /// <summary>Gets the number of tasks done today.</summary>
    public int DoneCount => Tasks.Done;

    /// <summary>Gets the number of all tasks of today.</summary>
    public int TotalCount => Tasks.Total;

    /// <summary>Gets the share of tasks done today, from 0 to 1, for the progress line.</summary>
    public double Progress => Tasks.Fraction;

    /// <summary>Gets a value indicating whether the bar is shown, i.e. at least one task is open.</summary>
    public bool IsVisible => Tasks.Open > 0;

    /// <summary>Gets a value indicating whether nothing is open.</summary>
    public bool HasNoOpenTasks => !IsVisible;

    /// <summary>Gets the text of the bar, e.g. "3 Aufgaben zu erledigen".</summary>
    public string Text => Format(Tasks.Open);

    /// <summary>
    /// Gets the text shown in the bar of the start page: the full text up to "Normal", the short form
    /// (e.g. "3 Aufgaben") from "Groß" on, where the full text would wrap to a second line (issue #80).
    /// </summary>
    public string BarText => UsesShortText(_settings.Current.TextScale) ? FormatShort(Tasks.Open) : Text;

    /// <summary>Gets the progress text, e.g. "2 von 5 heute erledigt".</summary>
    public string ProgressText => string.Format(CultureInfo.CurrentCulture, AppResources.TasksProgressFormat, Tasks.Done, Tasks.Total);

    /// <summary>Gets the text read by screen readers.</summary>
    public string AccessibleText => string.Format(CultureInfo.CurrentCulture, AppResources.TasksAccessibleFormat, Text, ProgressText);

    /// <summary>Gets the text for <paramref name="open"/> open tasks, in the singular for exactly one.</summary>
    public static string Format(int open) => open == 1
        ? AppResources.DashboardTaskBarOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.DashboardTaskBarFormat, open);

    /// <summary>Gets the short text for <paramref name="open"/> open tasks, in the singular for exactly one.</summary>
    public static string FormatShort(int open) => open == 1
        ? AppResources.DashboardTaskBarShortOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.DashboardTaskBarShortFormat, open);

    /// <summary>Gets whether the bar of the start page uses the short text at <paramref name="scale"/>.</summary>
    public static bool UsesShortText(TextScale scale) => scale is TextScale.Large or TextScale.ExtraLarge;

    /// <summary>Starts following card and text size changes while the page is shown.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _cards.CardsChanged += OnCardsChanged;
        _settings.Changed += OnSettingsChanged;
        OnPropertyChanged(nameof(BarText));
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
        _settings.Changed -= OnSettingsChanged;
    }

    private void OnSettingsChanged(object? sender, AppSettings e) =>
          _dispatcher.Post(() => OnPropertyChanged(nameof(BarText)));

    /// <summary>Counts the open tasks and the ones done today.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(RefreshAsync);

    /// <summary>Opens the tasks page of the bottom navigation.</summary>
    [RelayCommand]
    private Task OpenTasksAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.Tasks));

    partial void OnTasksChanged(DashboardTaskProgress? oldValue, DashboardTaskProgress newValue)
    {
        if ((oldValue?.Open > 0) != (newValue.Open > 0))
        {
            VisibilityChanged?.Invoke(this, newValue.Open > 0);
        }
    }

    private void OnCardsChanged(object? sender, EventArgs e) => _dispatcher.Post(async () =>
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Refreshing the task bar failed");
        }
    });

    private async Task RefreshAsync()
    {
        // Only the latest of overlapping refreshes is shown.
        var version = Interlocked.Increment(ref _refreshVersion);
        var startOfDay = DashboardTaskProgress.StartOfLocalDayUtc(_timeProvider.GetLocalNow());
        var open = await _cards.GetVisibleCardsAsync();
        var done = await _cards.GetCompletedSinceAsync(startOfDay);
        if (version == Volatile.Read(ref _refreshVersion))
        {
            Tasks = DashboardTaskProgress.Create(open.Count, done.Count);
        }
    }
}
