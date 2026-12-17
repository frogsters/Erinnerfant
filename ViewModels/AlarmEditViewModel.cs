using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Sets or changes one alarm (issue #106) with large buttons: hour and minute up and down, the weekdays to repeat on, save
/// and, for an existing alarm, delete.
/// </summary>
public partial class AlarmEditViewModel : ViewModelBase
{
    /// <summary>Name of the navigation parameter holding the alarm id.</summary>
    public const string AlarmIdParameter = "alarmId";

    private const int MinuteStep = 5;

    private readonly IAlarmService _alarms;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _alarmId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HourText), nameof(TimeText))]
    private int hour = 7;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinuteText), nameof(TimeText))]
    private int minute;

    [ObservableProperty]
    private string repeatText = AppResources.AlarmRepeatOnce;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private bool isExisting;

    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmEditViewModel"/> class.
    /// </summary>
    public AlarmEditViewModel(IAlarmService alarms, INavigationService navigation, IDialogService dialogs, ILogger<AlarmEditViewModel> logger)
        : base(logger)
    {
        _alarms = alarms;
        _navigation = navigation;
        _dialogs = dialogs;
        Weekdays = AlarmWeekdaysExtensions.WeekOrder.Select(day => new WeekdayToggleViewModel(day, false, UpdateRepeatText)).ToList();
    }

    /// <summary>Gets the page title.</summary>
    public string Title => IsExisting ? AppResources.AlarmEditTitleExisting : AppResources.AlarmEditTitleNew;

    /// <summary>Gets the hour, two digits.</summary>
    public string HourText => Hour.ToString("00", CultureInfo.InvariantCulture);

    /// <summary>Gets the minute, two digits.</summary>
    public string MinuteText => Minute.ToString("00", CultureInfo.InvariantCulture);

    /// <summary>Gets the whole time, e.g. "07:00", for screen readers.</summary>
    public string TimeText => ClockPresentation.FormatTime(Hour, Minute);

    /// <summary>Gets the weekday buttons, Monday first.</summary>
    public IReadOnlyList<WeekdayToggleViewModel> Weekdays { get; }

    /// <summary>Creates the navigation parameters that open the alarm <paramref name="alarmId"/>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid alarmId) =>
        new Dictionary<string, object> { [AlarmIdParameter] = alarmId };

    /// <summary>Selects the alarm to change; <c>null</c> sets a new one.</summary>
    public void Initialize(Guid? alarmId) => _alarmId = alarmId;

    /// <summary>Loads the alarm to change.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var alarm = _alarmId is { } id ? await _alarms.GetAlarmAsync(id) : null;
        IsExisting = alarm is not null;
        if (alarm is null)
        {
            return;
        }

        Hour = alarm.Hour;
        Minute = alarm.Minute;
        foreach (var day in Weekdays)
        {
            day.IsSelected = alarm.Weekdays.Includes(day.Day);
        }

        UpdateRepeatText();
    });

    [RelayCommand]
    private void HourUp() => Hour = (Hour + 1) % 24;

    [RelayCommand]
    private void HourDown() => Hour = (Hour + 23) % 24;

    [RelayCommand]
    private void MinuteUp() => Minute = ((Minute / MinuteStep) + 1) * MinuteStep % 60;

    [RelayCommand]
    private void MinuteDown() => Minute = ((((Minute + MinuteStep - 1) / MinuteStep) - 1) * MinuteStep + 60) % 60;

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        await _alarms.SaveAsync(IsExisting ? _alarmId : null, Hour, Minute, SelectedWeekdays());
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task DeleteAsync() => RunSafeAsync(async () =>
    {
        if (!IsExisting || _alarmId is not { } id)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.AlarmDeleteTitle,
            string.Format(CultureInfo.CurrentCulture, AppResources.AlarmDeleteMessageFormat, TimeText),
            AppResources.AlarmDeleteAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _alarms.DeleteAsync(id);
        await _navigation.GoBackAsync();
    });

    private AlarmWeekdays SelectedWeekdays() =>
        Weekdays.Where(d => d.IsSelected).Aggregate(AlarmWeekdays.None, (days, d) => days | d.Day.ToAlarmWeekday());

    private void UpdateRepeatText() => RepeatText = ClockPresentation.FormatRepeat(SelectedWeekdays());
}
