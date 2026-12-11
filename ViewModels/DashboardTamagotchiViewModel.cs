using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The elephant in the start page header (issue #31): its mood from the everyday activity of the last 48 hours, the
/// sky scene behind the large header and the feed overview a tap on the elephant opens.
/// </summary>
public sealed partial class DashboardTamagotchiViewModel : ViewModelBase
{
    private readonly ITamagotchiService _tamagotchi;
    private readonly IDemoModeService? _demo;
    private readonly TimeProvider _timeProvider;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasStatus),
        nameof(ShowMascot),
        nameof(ShowVisitors),
        nameof(Mood),
        nameof(MoodTitle),
        nameof(StatusText),
        nameof(EncouragementText),
        nameof(FeedIntro),
        nameof(AccessibleText),
        nameof(FeedItems))]
    private TamagotchiStatus? status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowVisitors))]
    private IReadOnlyList<SocialVisitorKind> visitors = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowScene), nameof(ShowMascot), nameof(ShowVisitors), nameof(WeatherBesideClock), nameof(WeatherAtRight))]
    private DashboardHeaderLayout layout = DashboardHeaderLayout.Plain;

    [ObservableProperty]
    private TamagotchiScene scene;

    [ObservableProperty]
    private bool animationsEnabled = true;

    [ObservableProperty]
    private bool isFeedOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardTamagotchiViewModel"/> class.
    /// </summary>
    /// <param name="tamagotchi">Reads the elephant's mood.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="demo">The demo mode, in which the visitors come and go within minutes (issue #33).</param>
    /// <param name="timeProvider">The clock of the visitors; the system clock by default.</param>
    public DashboardTamagotchiViewModel(
        ITamagotchiService tamagotchi,
        ILogger<DashboardTamagotchiViewModel> logger,
        IDemoModeService? demo = null,
        TimeProvider? timeProvider = null)
        : base(logger)
    {
        _tamagotchi = tamagotchi;
        _demo = demo;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Gets a value indicating whether visitor animals stand beside the elephant (issue #33).</summary>
    public bool ShowVisitors => ShowMascot && Visitors.Count > 0;

    /// <summary>Gets a value indicating whether the mood is known.</summary>
    public bool HasStatus => Status is not null;

    /// <summary>Gets a value indicating whether the sky with the landscape is drawn behind the large header.</summary>
    public bool ShowScene => Layout.ShowScene;

    /// <summary>Gets a value indicating whether the elephant is shown: with a known mood and the large header expanded.</summary>
    public bool ShowMascot => Layout.ShowMascot && HasStatus;

    /// <summary>Gets a value indicating whether the weather sits beside the clock.</summary>
    public bool WeatherBesideClock => Layout.WeatherBesideClock;

    /// <summary>Gets a value indicating whether the weather sits on the right of the large header, as without the elephant.</summary>
    public bool WeatherAtRight => !Layout.WeatherBesideClock;

    /// <summary>Gets the mood; happy until the first status is known.</summary>
    public TamagotchiMood Mood => Status?.Mood ?? TamagotchiMood.Happy;

    /// <summary>Gets the short name of the mood.</summary>
    public string MoodTitle => DashboardTamagotchiPresentation.GetMoodTitle(Mood);

    /// <summary>Gets the status line of the mood.</summary>
    public string StatusText => DashboardTamagotchiPresentation.GetStatusText(Mood);

    /// <summary>Gets the encouraging line of the mood.</summary>
    public string EncouragementText => DashboardTamagotchiPresentation.GetEncouragement(Mood);

    /// <summary>Gets the introduction of the feed overview.</summary>
    public string FeedIntro => DashboardTamagotchiPresentation.GetFeedIntro(Status?.Window ?? new TamagotchiOptions().Window);

    /// <summary>Gets the text read by screen readers for the elephant.</summary>
    public string AccessibleText => Status is null ? string.Empty : DashboardTamagotchiPresentation.GetAccessibleText(Status);

    /// <summary>Gets the lines of the feed overview.</summary>
    public IReadOnlyList<DashboardTamagotchiFeedItem> FeedItems =>
        Status is null ? [] : DashboardTamagotchiPresentation.GetFeedItems(Status);

    /// <summary>Applies the start page appearance and the header size.</summary>
    public void UpdateLayout(DashboardAppearance appearance, DashboardHeaderMode mode)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        Layout = DashboardHeaderLayout.Resolve(appearance, mode);
        Scene = appearance.TamagotchiScene;
        AnimationsEnabled = appearance.AnimationsEnabled;
        if (!Layout.ShowScene)
        {
            IsFeedOpen = false;
        }
    }

    /// <summary>Reads the mood again; while the elephant is hidden nothing is read.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!Layout.ShowScene)
        {
            return;
        }

        try
        {
            Status = await _tamagotchi.GetStatusAsync();
            Visitors = SocialVisitorPolicy.Resolve(Status, Scene, _timeProvider.GetUtcNow(), _demo?.IsEnabled == true);
        }
        catch (Exception ex)
        {
            // The elephant is a friendly extra: it keeps its last mood, or stays away, and the start page stays usable.
            Logger.LogError(ex, "Reading the elephant's mood failed");
        }
    }

    /// <summary>Opens or closes the feed overview.</summary>
    [RelayCommand]
    private void ToggleFeed() => IsFeedOpen = !IsFeedOpen && HasStatus;

    /// <summary>Closes the feed overview.</summary>
    [RelayCommand]
    private void CloseFeed() => IsFeedOpen = false;
}
