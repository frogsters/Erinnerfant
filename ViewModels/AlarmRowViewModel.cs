using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One alarm on the clock page (issue #106): its time, when it repeats and a switch to turn it on or off.
/// </summary>
public sealed partial class AlarmRowViewModel : ObservableObject
{
    private readonly Func<AlarmRowViewModel, bool, Task> _setEnabled;
    private readonly Func<AlarmRowViewModel, Task> _edit;
    private bool _isApplying;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isEnabled;

    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmRowViewModel"/> class.
    /// </summary>
    /// <param name="alarm">The alarm.</param>
    /// <param name="zone">The local time zone, for the end of a snooze.</param>
    /// <param name="setEnabled">Called when the user flips the switch.</param>
    /// <param name="edit">Called when the user taps the alarm.</param>
    public AlarmRowViewModel(Alarm alarm, TimeZoneInfo zone, Func<AlarmRowViewModel, bool, Task> setEnabled, Func<AlarmRowViewModel, Task> edit)
    {
        ArgumentNullException.ThrowIfNull(alarm);
        ArgumentNullException.ThrowIfNull(zone);
        Id = alarm.Id;
        TimeText = ClockPresentation.FormatTime(alarm.Hour, alarm.Minute);
        RepeatText = ClockPresentation.FormatRepeat(alarm.Weekdays);
        SnoozeText = alarm is { IsEnabled: true, IsSnoozed: true, NextTriggerAt: { } until }
            ? string.Format(
                CultureInfo.CurrentCulture,
                AppResources.AlarmSnoozedUntilFormat,
                ClockPresentation.FormatTime(TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(until, DateTimeKind.Utc)), zone)))
            : string.Empty;
        isEnabled = alarm.IsEnabled;
        _setEnabled = setEnabled;
        _edit = edit;
    }

    /// <summary>Gets the alarm id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the alarm time, e.g. "07:00".</summary>
    public string TimeText { get; }

    /// <summary>Gets when the alarm repeats, e.g. "Täglich".</summary>
    public string RepeatText { get; }

    /// <summary>Gets "Schlummert bis 07:05" while snoozed, otherwise empty.</summary>
    public string SnoozeText { get; }

    /// <summary>Gets a value indicating whether the alarm is snoozed.</summary>
    public bool IsSnoozed => SnoozeText.Length > 0;

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => string.Format(
        CultureInfo.CurrentCulture,
        AppResources.AlarmRowDescriptionFormat,
        TimeText,
        RepeatText,
        IsEnabled ? AppResources.AlarmStateOn : AppResources.AlarmStateOff);

    /// <summary>Shows a state without reporting it as a user change, e.g. after saving failed.</summary>
    internal void ApplyEnabled(bool value)
    {
        _isApplying = true;
        try
        {
            IsEnabled = value;
        }
        finally
        {
            _isApplying = false;
        }
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (!_isApplying)
        {
            _ = _setEnabled(this, value);
        }
    }

    [RelayCommand]
    private Task EditAsync() => _edit(this);
}
