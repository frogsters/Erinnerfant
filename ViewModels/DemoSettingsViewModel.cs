using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The demo area of the admin settings (issue #73): the demo mode switch, demo notifications with an optional delay, the
/// real sounds of the app and a temporary elephant mood. Nothing here writes real tasks, appointments or statistics.
/// </summary>
public sealed partial class DemoSettingsViewModel : AdminViewModelBase
{
    /// <summary>Choice value of the real operation in <see cref="MoodGroup"/>.</summary>
    public const string RealMood = "real";

    private readonly ISettingsService _settings;
    private readonly IDemoNotificationService _notifications;
    private readonly IDemoMoodOverride _moodOverride;
    private readonly IAppTonePlayer? _tones;
    private TimeSpan _delay = TimeSpan.Zero;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotificationStatus))]
    private string? notificationStatusText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSoundStatus))]
    private string? soundStatusText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMoodOverride), nameof(PreviewMood), nameof(PreviewScene), nameof(MoodStatusText), nameof(PreviewDescription))]
    private TamagotchiMood? demoMood;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoSettingsViewModel"/> class.
    /// </summary>
    public DemoSettingsViewModel(
        ISettingsService settings,
        IDemoNotificationService notifications,
        IDemoMoodOverride moodOverride,
        IAdminSessionService adminSession,
        ILogger<DemoSettingsViewModel> logger,
        IAppTonePlayer? tones = null)
        : base(adminSession, logger)
    {
        _settings = settings;
        _notifications = notifications;
        _moodOverride = moodOverride;
        _tones = tones;
        demoMood = moodOverride.Mood;

        DemoGroup = new ChoiceGroupViewModel(
            AppResources.DemoModeTitle,
            settings.Current.DemoMode,
            [new Choice(AppResources.KioskOff, false), new Choice(AppResources.KioskOn, true)],
            value => SaveDemoMode((bool)value),
            AppResources.DemoModeHint);
        DelayGroup = new ChoiceGroupViewModel(
            AppResources.DemoNotificationDelayTitle,
            _delay,
            DemoNotifications.Delays.Select(CreateDelayChoice),
            value => _delay = (TimeSpan)value,
            preferSegmentedRow: true);
        MoodGroup = new ChoiceGroupViewModel(
            AppResources.DemoMoodTitle,
            (object?)demoMood ?? RealMood,
            [
                new Choice(AppResources.DemoMoodReal, RealMood, ShortTitle: AppResources.DemoMoodRealShort),
                new Choice(AppResources.TamagotchiMoodOverjoyed, TamagotchiMood.Overjoyed),
                new Choice(AppResources.TamagotchiMoodHappy, TamagotchiMood.Happy),
                new Choice(AppResources.TamagotchiMoodSad, TamagotchiMood.Sad),
                new Choice(AppResources.TamagotchiMoodAngry, TamagotchiMood.Angry)
            ],
            value => SelectMoodCommand.Execute(value as TamagotchiMood?),
            AppResources.DemoMoodHint,
            preferSegmentedRow: true);
    }

    /// <summary>Gets the switch of the demo mode (issue #33).</summary>
    public ChoiceGroupViewModel DemoGroup { get; }

    /// <summary>Gets the delay of the demo notifications.</summary>
    public ChoiceGroupViewModel DelayGroup { get; }

    /// <summary>Gets the demo mood of the elephant, including the real operation.</summary>
    public ChoiceGroupViewModel MoodGroup { get; }

    /// <summary>Gets the currently selected notification delay.</summary>
    public TimeSpan Delay => _delay;

    /// <summary>Gets a value indicating whether <see cref="NotificationStatusText"/> is shown.</summary>
    public bool HasNotificationStatus => !string.IsNullOrEmpty(NotificationStatusText);

    /// <summary>Gets a value indicating whether <see cref="SoundStatusText"/> is shown.</summary>
    public bool HasSoundStatus => !string.IsNullOrEmpty(SoundStatusText);

    /// <summary>Gets a value indicating whether a demo mood replaces the real one.</summary>
    public bool HasMoodOverride => DemoMood is not null;

    /// <summary>Gets the mood of the preview elephant.</summary>
    public TamagotchiMood PreviewMood => DemoMood ?? TamagotchiMood.Happy;

    /// <summary>Gets the landscape behind the preview elephant, following the shown mood like on the start page (issue #79).</summary>
    public TamagotchiScene PreviewScene => TamagotchiLandscape.For(PreviewMood);

    /// <summary>Gets the text read by screen readers for the preview elephant.</summary>
    public string PreviewDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.DemoMoodPreviewDescription, DashboardTamagotchiPresentation.GetMoodTitle(PreviewMood));

    /// <summary>Gets the line telling whether the start page shows a demo mood.</summary>
    public string MoodStatusText => DemoMood is { } mood
        ? string.Format(CultureInfo.CurrentCulture, AppResources.DemoMoodActive, DashboardTamagotchiPresentation.GetMoodTitle(mood))
        : AppResources.DemoMoodInactive;

    /// <summary>Sends the demo hint with the elephant trumpet.</summary>
    [RelayCommand]
    private Task SendReminderAsync() => SendAsync(DemoNotificationKind.Reminder);

    /// <summary>Sends the demo gentle impulse with the soft chime.</summary>
    [RelayCommand]
    private Task SendGentleImpulseAsync() => SendAsync(DemoNotificationKind.GentleImpulse);

    /// <summary>Plays the elephant trumpet, the start tone of all app messages.</summary>
    [RelayCommand]
    private Task PlayTrumpetAsync() => PlayAsync(t => t.PlayStartToneAsync());

    /// <summary>Plays the soft chime of the gentle impulses.</summary>
    [RelayCommand]
    private Task PlayChimeAsync() => PlayAsync(t => t.PlaySoftChimeAsync());

    /// <summary>Plays the sad elephant.</summary>
    [RelayCommand]
    private Task PlaySadToneAsync() => PlayAsync(t => t.PlaySadToneAsync());

    /// <summary>Shows <paramref name="mood"/> on the start page, or the real mood for <c>null</c>; the sad one also sounds.</summary>
    [RelayCommand]
    private Task SelectMoodAsync(TamagotchiMood? mood) => RunAdminAsync(async () =>
    {
        _moodOverride.Set(mood);
        DemoMood = _moodOverride.Mood;
        if (mood == TamagotchiMood.Sad)
        {
            await PlaySadToneAsync();
        }
    });

    private Task SendAsync(DemoNotificationKind kind) => RunAdminAsync(async () =>
    {
        var outcome = await _notifications.TriggerAsync(kind, _delay);
        NotificationStatusText = outcome == DemoNotificationOutcome.Shown
            ? AppResources.DemoNotificationShown
            : string.Format(CultureInfo.CurrentCulture, AppResources.DemoNotificationScheduled, (int)_delay.TotalSeconds);
    });

    private async Task PlayAsync(Func<IAppTonePlayer, Task<AppTonePlayResult>> play)
    {
        try
        {
            var result = _tones is null ? AppTonePlayResult.Unsupported : await play(_tones);
            SoundStatusText = result switch
            {
                AppTonePlayResult.Played => AppResources.DemoSoundPlayed,
                AppTonePlayResult.Silenced => AppResources.ToneTestSilenced,
                AppTonePlayResult.Unsupported => AppResources.DemoSoundUnsupported,
                _ => AppResources.ErrorGeneric
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Playing a demo sound failed");
            SoundStatusText = AppResources.ErrorGeneric;
        }
    }

    private void SaveDemoMode(bool enabled)
    {
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Switching the demo mode refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _settings.Save(_settings.Current with { DemoMode = enabled });
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the demo mode failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private static Choice CreateDelayChoice(TimeSpan delay) => delay == TimeSpan.Zero
        ? new Choice(AppResources.DemoNotificationDelayNow, delay)
        : new Choice(
            string.Format(CultureInfo.CurrentCulture, AppResources.DemoNotificationDelaySeconds, (int)delay.TotalSeconds),
            delay,
            ShortTitle: string.Format(CultureInfo.CurrentCulture, AppResources.DemoNotificationDelaySecondsShort, (int)delay.TotalSeconds));
}
