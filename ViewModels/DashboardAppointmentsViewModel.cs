using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The optional appointments widget of the start page (issue #100): one tile with a line per appointment of today and the
/// next few ones, the remaining time on the left and the title beside it. The data comes from <see cref="ICalendarService"/>
/// (device calendar and local appointments), so no extra permission is involved; without calendar access only local
/// appointments show up.
/// </summary>
/// <remarks>
/// The lines are recomputed from the loaded appointments at every full minute while the start page is shown, so the
/// remaining time and the strike-through stay correct; the appointments are read again whenever the start page appears
/// and when the day changes.
/// </remarks>
public sealed partial class DashboardAppointmentsViewModel : ViewModelBase
{
    private readonly ICalendarService _calendar;
    private readonly IFeatureFlagService _features;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly ISettingsService _settings;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private IReadOnlyList<Appointment> _appointments = [];
    private DateTime _loadedOn;
    private ITimer? _minuteTimer;
    private bool _isActive;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    private bool hasNoAppointments;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardAppointmentsViewModel"/> class.
    /// </summary>
    public DashboardAppointmentsViewModel(
        ICalendarService calendar,
        IFeatureFlagService features,
        IDashboardWidgetSettingsService widgets,
        ISettingsService settings,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        TimeProvider time,
        ILogger<DashboardAppointmentsViewModel> logger)
        : base(logger)
    {
        _calendar = calendar;
        _features = features;
        _widgets = widgets;
        _settings = settings;
        _navigation = navigation;
        _dispatcher = dispatcher;
        _time = time;
    }

    /// <summary>Gets the lines of the widget, ordered as they are shown.</summary>
    public ObservableCollection<DashboardAppointmentRow> Rows { get; } = [];

    /// <summary>Starts the minute refresh, aligned to the next full minute, and follows the text size.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _settings.Changed += OnSettingsChanged;
        var now = _time.GetLocalNow();
        var untilNextMinute = TimeSpan.FromSeconds(60 - now.Second) - TimeSpan.FromMilliseconds(now.Millisecond);
        _minuteTimer = _time.CreateTimer(_ => _dispatcher.Post(OnMinute), null, untilNextMinute, TimeSpan.FromMinutes(1));
    }

    /// <summary>Stops the minute refresh and following the text size.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _settings.Changed -= OnSettingsChanged;
        _minuteTimer?.Dispose();
        _minuteTimer = null;
    }

    /// <summary>
    /// Reads the appointments; the widget is hidden while the appointments feature or the widget switch is off, so it
    /// leaves no gap.
    /// </summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!_features.IsEnabled(FeatureNames.Appointments) || !_widgets.Current.ShowAppointmentsWidget)
        {
            _appointments = [];
            Show([]);
            IsAvailable = false;
            HasNoAppointments = false;
            return;
        }

        var now = _time.GetLocalNow().DateTime;
        _appointments = await _calendar.GetAppointmentsAsync(now.Date, now.Date.AddDays(DashboardAppointmentPresentation.LookaheadDays));
        _loadedOn = now.Date;
        IsAvailable = true;
        Rebuild();
    });

    /// <summary>Opens the full appointment list.</summary>
    [RelayCommand]
    private Task OpenAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.Appointments));

    private void OnMinute()
    {
        if (!IsAvailable)
        {
            return;
        }

        // After midnight "today" is another day, so the appointments are read again instead of only recomputed.
        if (_time.GetLocalNow().Date != _loadedOn)
        {
            _ = LoadAsync();
            return;
        }

        Rebuild();
    }

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(() =>
    {
        if (IsAvailable)
        {
            Rebuild();
        }
    });

    private void Rebuild()
    {
        var now = _time.GetLocalNow().DateTime;
        var rows = DashboardAppointmentPresentation.BuildRows(_appointments, now, DashboardAppointmentPresentation.MaxRows(_settings.Current.TextScale));
        Show(rows);
        HasNoAppointments = rows.Count == 0;
    }

    private void Show(IReadOnlyList<DashboardAppointmentRow> rows)
    {
        if (Rows.SequenceEqual(rows))
        {
            return;
        }

        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(row);
        }
    }
}
