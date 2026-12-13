using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Power;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin settings of the proactive hints (issue #22): the minimum call duration that counts as contact and the
/// thresholds below which a vehicle trip is not evaluated; the channel of the call reminder, the start tone preview and
/// the demo mode (issue #33); the gentle impulses with their quiet hours (issue #37). Changes are saved immediately.
/// </summary>
public partial class ProactiveSettingsViewModel : AdminViewModelBase
{
    private static readonly int[] CallSeconds = [30, 45, 60, 90, 120];
    private static readonly int[] TripMinutes = [2, 5, 10, 15];
    private static readonly int[] TripMeters = [1000, 2000, 3000, 5000];
    private static readonly int[] MorningMinutes = [420, 450, 480, 510, 540, 570, 600];

    private readonly ISettingsService _settings;
    private readonly ProactiveWorkerOptions _options;
    private string _rulesText = string.Empty;
    private readonly INavigationService _navigation;
    private readonly IAppTonePlayer? _tones;
    private readonly IBatteryOptimizationService? _battery;
    private bool _batteryExempt;
    private string? _toneStatusText;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveSettingsViewModel"/> class.
    /// </summary>
    public ProactiveSettingsViewModel(
        ISettingsService settings,
        INavigationService navigation,
        ProactiveWorkerOptions options,
        IAdminSessionService adminSession,
        ILogger<ProactiveSettingsViewModel> logger,
        IAppTonePlayer? tones = null,
        IBatteryOptimizationService? battery = null)
        : base(adminSession, logger)
    {
        _settings = settings;
        _options = options;
        _navigation = navigation;
        _tones = tones;
        _battery = battery;
        _batteryExempt = battery?.IsIgnoringBatteryOptimizations() ?? false;
        var current = settings.Current;

        ReminderGroup = new ChoiceGroupViewModel(
            AppResources.CallReminderChannelTitle,
            current.CallNoteReminderChannel,
            [
                new Choice(AppResources.CallReminderChannelBoth, CallNoteReminderChannel.Both, ShortTitle: AppResources.CallReminderChannelBothShort),
                new Choice(AppResources.CallReminderChannelNotification, CallNoteReminderChannel.AndroidNotificationOnly, ShortTitle: AppResources.CallReminderChannelNotificationShort),
                new Choice(AppResources.CallReminderChannelCard, CallNoteReminderChannel.DashboardCardOnly, ShortTitle: AppResources.CallReminderChannelCardShort)
            ],
            value => Save(s => s with { CallNoteReminderChannel = (CallNoteReminderChannel)value }),
            AppResources.CallReminderChannelHint,
            preferSegmentedRow: true);
        DemoGroup = new ChoiceGroupViewModel(
            AppResources.DemoModeTitle,
            current.DemoMode,
            [new Choice(AppResources.KioskOff, false), new Choice(AppResources.KioskOn, true)],
            value => Save(s => s with { DemoMode = (bool)value }),
            AppResources.DemoModeHint);

        UpdateRulesText();

        // Gentle impulses (issue #37): calm defaults, each switchable on its own.
        EngagementGroups =
        [
            new ChoiceGroupViewModel(
                AppResources.CheckInsTitle,
                current.DailyCheckIns,
                [new Choice(AppResources.KioskOff, false), new Choice(AppResources.KioskOn, true)],
                value => Save(s => s with { DailyCheckIns = (bool)value }),
                AppResources.CheckInsHint),
            new ChoiceGroupViewModel(
                AppResources.CheckInsPerDayTitle,
                current.CheckInsPerDay,
                Enumerable.Range(AppSettings.MinCheckInsPerDay, AppSettings.MaxCheckInsPerDay - AppSettings.MinCheckInsPerDay + 1)
                    .Select(count => new Choice(
                        string.Format(CultureInfo.CurrentCulture, AppResources.CheckInsPerDayFormat, count),
                        count,
                        ShortTitle: string.Format(CultureInfo.CurrentCulture, AppResources.CheckInsPerDayShortFormat, count))),
                value => Save(s => s with { CheckInsPerDay = (int)value }),
                AppResources.CheckInsPerDayHint,
                preferSegmentedRow: true),
            new ChoiceGroupViewModel(
                AppResources.AppOpenGreetingTitle,
                current.AppOpenGreeting,
                [
                    new Choice(AppResources.KioskOff, AppOpenGreeting.Off),
                    new Choice(AppResources.AppOpenGreetingChime, AppOpenGreeting.Chime),
                    new Choice(AppResources.AppOpenGreetingVoice, AppOpenGreeting.ChimeAndVoice, ShortTitle: AppResources.AppOpenGreetingVoiceShort)
                ],
                value => Save(s => s with { AppOpenGreeting = (AppOpenGreeting)value }),
                AppResources.AppOpenGreetingHint,
                preferSegmentedRow: true),
            new ChoiceGroupViewModel(
                AppResources.GentleHapticsTitle,
                current.GentleHaptics,
                [new Choice(AppResources.KioskOff, false), new Choice(AppResources.KioskOn, true)],
                value => Save(s => s with { GentleHaptics = (bool)value }),
                AppResources.GentleHapticsHint),
            new ChoiceGroupViewModel(
                AppResources.QuietHoursTitle,
                current.QuietHours,
                [
                    new Choice(AppResources.QuietHoursEarly, QuietHoursPreset.Early, ShortTitle: AppResources.QuietHoursEarlyShort),
                    new Choice(AppResources.QuietHoursStandard, QuietHoursPreset.Standard, ShortTitle: AppResources.QuietHoursStandardShort),
                    new Choice(AppResources.QuietHoursLate, QuietHoursPreset.Late, ShortTitle: AppResources.QuietHoursLateShort)
                ],
                value =>
                {
                    Save(s => s with { QuietHours = (QuietHoursPreset)value });
                    UpdateRulesText();
                },
                AppResources.QuietHoursHint,
                preferSegmentedRow: true),

            // Morning routine (issue #49): on by default at 08:30.
            new ChoiceGroupViewModel(
                AppResources.MorningRoutineSettingTitle,
                current.MorningRoutine,
                [new Choice(AppResources.KioskOff, false), new Choice(AppResources.KioskOn, true)],
                value => Save(s => s with { MorningRoutine = (bool)value }),
                AppResources.MorningRoutineSettingHint),
            new ChoiceGroupViewModel(
                AppResources.MorningRoutineTimeTitle,
                current.MorningRoutineMinutes,
                (MorningMinutes.Contains(current.MorningRoutineMinutes) ? MorningMinutes : MorningMinutes.Append(current.MorningRoutineMinutes).Order().ToArray())
                    .Select(m => new Choice(string.Format(CultureInfo.CurrentCulture, AppResources.MorningRoutineTimeFormat, TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(m))), m)),
                value => Save(s => s with { MorningRoutineMinutes = (int)value }))
        ];

        Groups =
        [
            Group(
                AppResources.SettingsMinimumCallTitle,
                current.MinimumCallSeconds,
                CallSeconds,
                AppResources.SettingsSecondsFormat,
                AppResources.SettingsSecondsShortFormat,
                seconds => seconds,
                (s, value) => s with { MinimumCallSeconds = value },
                AppResources.SettingsMinimumCallHint),
            Group(
                AppResources.SettingsMinimumTripTimeTitle,
                current.MinimumTripMinutes,
                TripMinutes,
                AppResources.SettingsMinutesFormat,
                AppResources.SettingsMinutesShortFormat,
                minutes => minutes,
                (s, value) => s with { MinimumTripMinutes = value },
                AppResources.SettingsMinimumTripHint),
            Group(
                AppResources.SettingsMinimumTripDistanceTitle,
                current.MinimumTripMeters,
                TripMeters,
                AppResources.SettingsKilometersFormat,
                AppResources.SettingsKilometersFormat,
                meters => meters / 1000.0,
                (s, value) => s with { MinimumTripMeters = value })
        ];
    }

    /// <summary>Gets the rules of the hints: hourly and daily budget, the chosen quiet hours and the dismiss cooldown.</summary>
    public string RulesText
    {
        get => _rulesText;
        private set => SetProperty(ref _rulesText, value);
    }

    /// <summary>Gets the switches of the gentle impulses (issue #37): check-ins, greeting, vibration and quiet hours.</summary>
    public IReadOnlyList<ChoiceGroupViewModel> EngagementGroups { get; }

    /// <summary>Gets how the reminder to note a finished call is delivered (issue #33).</summary>
    public ChoiceGroupViewModel ReminderGroup { get; }

    /// <summary>Gets the switch of the demo mode (issue #33).</summary>
    public ChoiceGroupViewModel DemoGroup { get; }

    /// <summary>Gets the outcome of the last start tone preview, or <c>null</c>.</summary>
    public string? ToneStatusText
    {
        get => _toneStatusText;
        private set
        {
            if (SetProperty(ref _toneStatusText, value))
            {
                OnPropertyChanged(nameof(HasToneStatus));
            }
        }
    }

    /// <summary>Gets a value indicating whether <see cref="ToneStatusText"/> is shown.</summary>
    public bool HasToneStatus => !string.IsNullOrEmpty(ToneStatusText);

    /// <summary>Gets the settings groups shown on the page.</summary>
    public IReadOnlyList<ChoiceGroupViewModel> Groups { get; }

    /// <summary>Opens the list of recorded entries, where single entries can be excluded from the evaluation.</summary>
    [RelayCommand]
    private Task OpenRecordsAsync() => RunAdminAsync(() => _navigation.PushAsync(Routes.ScoringRecords));

    /// <summary>Opens the morning routine right away, e.g. to try it without waiting for the morning (issue #49).</summary>
    [RelayCommand]
    private Task TryMorningRoutineAsync() => RunAdminAsync(() => _navigation.PushAsync(Routes.MorningRoutine));

    /// <summary>Plays the elephant trumpet once, the start tone of all app messages (issue #33).</summary>
    [RelayCommand]
    private async Task TestToneAsync()
    {
        try
        {
            var result = _tones is null ? AppTonePlayResult.Unsupported : await _tones.PlayStartToneAsync();
            ToneStatusText = result switch
            {
                AppTonePlayResult.Played => AppResources.ToneTestPlayed,
                AppTonePlayResult.Silenced => AppResources.ToneTestSilenced,
                AppTonePlayResult.Unsupported => AppResources.ToneTestUnsupported,
                _ => AppResources.ErrorGeneric
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Playing the start tone failed");
            ToneStatusText = AppResources.ErrorGeneric;
        }
    }

    /// <summary>Gets a value indicating whether the battery optimization row is shown (issue #33).</summary>
    public bool IsBatteryOptimizationSupported => _battery?.IsSupported == true;

    /// <summary>Gets the current battery optimization state.</summary>
    public string BatteryStatusText => _batteryExempt
        ? AppResources.BatteryOptimizationUnrestricted
        : AppResources.BatteryOptimizationRestricted;

    /// <summary>Gets a value indicating whether the exemption can still be requested.</summary>
    public bool CanRequestBatteryExemption => IsBatteryOptimizationSupported && !_batteryExempt;

    /// <summary>Reads the battery optimization state again, e.g. when the page appears after the system dialog.</summary>
    [RelayCommand]
    private void RefreshBatteryStatus()
    {
        if (_battery is null)
        {
            return;
        }

        try
        {
            _batteryExempt = _battery.IsIgnoringBatteryOptimizations();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Reading the battery optimization state failed");
        }

        OnPropertyChanged(nameof(BatteryStatusText));
        OnPropertyChanged(nameof(CanRequestBatteryExemption));
    }

    /// <summary>Opens the system list of battery optimization, where Erinnerfant can be set to "Nicht eingeschränkt".</summary>
    [RelayCommand]
    private Task RequestBatteryExemptionAsync() => RunAdminAsync(async () =>
    {
        if (_battery is null)
        {
            return;
        }

        try
        {
            await _battery.OpenOptimizationSettingsAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Opening the battery optimization settings failed");
        }

        RefreshBatteryStatus();
    });

    /// <summary>
    /// Builds a choice group of numbers; a stored value outside the presets stays selectable. The group is a segmented
    /// row while it has 3 to 5 options, so that extra value can turn it back into a list.
    /// </summary>
    private ChoiceGroupViewModel Group(
        string title,
        int current,
        int[] presets,
        string format,
        string shortFormat,
        Func<int, double> toDisplay,
        Func<AppSettings, int, AppSettings> change,
        string? hint = null)
    {
        var values = presets.Contains(current) ? presets : presets.Append(current).Order().ToArray();
        var choices = values.Select(v => new Choice(
            string.Format(CultureInfo.CurrentCulture, format, toDisplay(v)),
            v,
            ShortTitle: string.Format(CultureInfo.CurrentCulture, shortFormat, toDisplay(v))));
        return new ChoiceGroupViewModel(title, current, choices, value => Save(s => change(s, (int)value)), hint, preferSegmentedRow: true);
    }

    private void UpdateRulesText()
    {
        var quiet = QuietHours.For(_settings.Current.QuietHours);
        RulesText = string.Format(
            CultureInfo.CurrentCulture,
            AppResources.ProactiveSettingsRulesFormat,
            _options.MaxPerHour,
            _options.MaxPerDay,
            quiet.Start,
            quiet.End);
    }

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Saving the hint settings refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _settings.Save(change(_settings.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the hint settings failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }
}
