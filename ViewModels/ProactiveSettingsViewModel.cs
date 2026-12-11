using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin settings of the proactive hints (issue #22): the minimum call duration that counts as contact and the
/// thresholds below which a vehicle trip is not evaluated. Changes are saved immediately.
/// </summary>
public partial class ProactiveSettingsViewModel : AdminViewModelBase
{
    private static readonly int[] CallSeconds = [30, 45, 60, 90, 120];
    private static readonly int[] TripMinutes = [2, 5, 10, 15];
    private static readonly int[] TripMeters = [1000, 2000, 3000, 5000];

    private readonly ISettingsService _settings;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveSettingsViewModel"/> class.
    /// </summary>
    public ProactiveSettingsViewModel(
        ISettingsService settings,
        INavigationService navigation,
        ProactiveWorkerOptions options,
        IAdminSessionService adminSession,
        ILogger<ProactiveSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _settings = settings;
        _navigation = navigation;
        var current = settings.Current;

        RulesText = string.Format(
            CultureInfo.CurrentCulture,
            AppResources.ProactiveSettingsRulesFormat,
            options.MaxPerHour,
            options.MaxPerDay,
            options.QuietHoursStart,
            options.QuietHoursEnd);

        Groups =
        [
            Group(
                AppResources.SettingsMinimumCallTitle,
                current.MinimumCallSeconds,
                CallSeconds,
                AppResources.SettingsSecondsFormat,
                seconds => seconds,
                (s, value) => s with { MinimumCallSeconds = value },
                AppResources.SettingsMinimumCallHint),
            Group(
                AppResources.SettingsMinimumTripTimeTitle,
                current.MinimumTripMinutes,
                TripMinutes,
                AppResources.SettingsMinutesFormat,
                minutes => minutes,
                (s, value) => s with { MinimumTripMinutes = value },
                AppResources.SettingsMinimumTripHint),
            Group(
                AppResources.SettingsMinimumTripDistanceTitle,
                current.MinimumTripMeters,
                TripMeters,
                AppResources.SettingsKilometersFormat,
                meters => meters / 1000.0,
                (s, value) => s with { MinimumTripMeters = value })
        ];
    }

    /// <summary>Gets the fixed rules of the hints: hourly and daily budget, quiet hours and the dismiss cooldown.</summary>
    public string RulesText { get; }

    /// <summary>Gets the settings groups shown on the page.</summary>
    public IReadOnlyList<ChoiceGroupViewModel> Groups { get; }

    /// <summary>Opens the list of recorded entries, where single entries can be excluded from the evaluation.</summary>
    [RelayCommand]
    private Task OpenRecordsAsync() => RunAdminAsync(() => _navigation.PushAsync(Routes.ScoringRecords));

    /// <summary>Builds a choice group; a stored value outside the presets stays selectable.</summary>
    private ChoiceGroupViewModel Group(
        string title,
        int current,
        int[] presets,
        string format,
        Func<int, double> toDisplay,
        Func<AppSettings, int, AppSettings> change,
        string? hint = null)
    {
        var values = presets.Contains(current) ? presets : presets.Append(current).Order().ToArray();
        var choices = values.Select(v => new Choice(string.Format(CultureInfo.CurrentCulture, format, toDisplay(v)), v));
        return new ChoiceGroupViewModel(title, current, choices, value => Save(s => change(s, (int)value)), hint);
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
