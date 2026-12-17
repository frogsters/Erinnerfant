using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The own clock page (issue #106), opened by a tap on the start page clock: the time, the date and the alarms the senior
/// sets himself. It stays inside Erinnerfant, so it also works in the kiosk mode.
/// </summary>
public partial class ClockViewModel : ViewModelBase
{
    private readonly IAlarmService _alarms;
    private readonly IAlarmPermissionService _permissions;
    private readonly ISystemClockMonitor _systemClock;
    private readonly TimeProvider _time;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IKioskService _kiosk;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;

    [ObservableProperty]
    private string timeText = string.Empty;

    [ObservableProperty]
    private string dateText = string.Empty;

    [ObservableProperty]
    private bool hasNoAlarms;

    [ObservableProperty]
    private bool showPermissionHint;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClockViewModel"/> class.
    /// </summary>
    public ClockViewModel(
        IAlarmService alarms,
        IAlarmPermissionService permissions,
        ISystemClockMonitor systemClock,
        TimeProvider time,
        INavigationService navigation,
        IDialogService dialogs,
        IKioskService kiosk,
        IUiDispatcher dispatcher,
        ILogger<ClockViewModel> logger)
        : base(logger)
    {
        _alarms = alarms;
        _permissions = permissions;
        _systemClock = systemClock;
        _time = time;
        _navigation = navigation;
        _dialogs = dialogs;
        _kiosk = kiosk;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets the alarms ordered by time.</summary>
    public ObservableCollection<AlarmRowViewModel> Alarms { get; } = new();

    /// <summary>Starts following the time and the alarms; call when the page appears.</summary>
    public async Task ActivateAsync()
    {
        if (!_isActive)
        {
            _isActive = true;
            _systemClock.TimeChanged += OnTimeChanged;
            _alarms.AlarmsChanged += OnAlarmsChanged;
        }

        UpdateClock();
        ShowPermissionHint = !_permissions.GetStatus().IsComplete;
        await LoadAsync();
    }

    /// <summary>Stops following the time and the alarms; call when the page disappears.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _systemClock.TimeChanged -= OnTimeChanged;
        _alarms.AlarmsChanged -= OnAlarmsChanged;
    }

    /// <summary>Reads the time and date again.</summary>
    internal void UpdateClock()
    {
        var now = _time.GetLocalNow();
        TimeText = ClockPresentation.FormatTime(now);
        DateText = ClockPresentation.FormatDate(now);
    }

    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var alarms = await _alarms.GetAlarmsAsync();
        Alarms.Clear();
        foreach (var alarm in alarms)
        {
            Alarms.Add(new AlarmRowViewModel(alarm, _time.LocalTimeZone, SetEnabledAsync, EditAsync));
        }

        HasNoAlarms = Alarms.Count == 0;
    });

    [RelayCommand]
    private Task AddAlarmAsync() => _navigation.PushAsync(Routes.AlarmEdit);

    [RelayCommand]
    private async Task AllowAlarmsAsync()
    {
        if (_kiosk.IsActive)
        {
            await _dialogs.AlertAsync(AppResources.ClockAlarmPermissionKioskTitle, AppResources.ClockAlarmPermissionKioskMessage, AppResources.CommonClose);
            return;
        }

        _permissions.OpenSettings();
    }

    private Task EditAsync(AlarmRowViewModel row) =>
        _navigation.PushAsync(Routes.AlarmEdit, AlarmEditViewModel.CreateParameters(row.Id));

    private Task SetEnabledAsync(AlarmRowViewModel row, bool isEnabled) => RunSafeAsync(async () =>
    {
        try
        {
            await _alarms.SetEnabledAsync(row.Id, isEnabled);
        }
        catch
        {
            row.ApplyEnabled(!isEnabled);
            throw;
        }
    });

    private void OnTimeChanged(object? sender, EventArgs e) => _dispatcher.Post(UpdateClock);

    private void OnAlarmsChanged(object? sender, EventArgs e) => _dispatcher.Post(() => _ = LoadAsync());
}
