using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Proactive;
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
    private readonly IDemoMoodOverride? _moodOverride;
    private readonly TimeProvider _timeProvider;
    private readonly IElephantSceneState? _sceneState;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasStatus),
        nameof(ShowMascot),
        nameof(ShowVisitors),
        nameof(Mood),
        nameof(Scene),
        nameof(MoodTitle),
        nameof(StatusText),
        nameof(EncouragementText),
        nameof(FeedIntro),
        nameof(AccessibleText),
        nameof(FeedItems),
        nameof(ShowInvitation))]
    private TamagotchiStatus? status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowVisitors), nameof(InvitationText))]
    private IReadOnlyList<SocialVisitorKind> visitors = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowScene), nameof(ShowMascot), nameof(ShowVisitors), nameof(WeatherBesideClock), nameof(WeatherAtRight), nameof(ShowInvitation))]
    private DashboardHeaderLayout layout = DashboardHeaderLayout.Plain;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowInvitation), nameof(InvitationText))]
    private EngagementInvitation? invitation;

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
    /// <param name="moodOverride">The temporary demo mood of the demo area (issue #73), shown instead of the real one.</param>
    /// <param name="sceneState">Receives the shown landscape, so task colors can follow it (issue #87).</param>
    public DashboardTamagotchiViewModel(
        ITamagotchiService tamagotchi,
        ILogger<DashboardTamagotchiViewModel> logger,
        IDemoModeService? demo = null,
        TimeProvider? timeProvider = null,
        IDemoMoodOverride? moodOverride = null,
        IElephantSceneState? sceneState = null)
        : base(logger)
    {
        _sceneState = sceneState;
        _tamagotchi = tamagotchi;
        _demo = demo;
        _moodOverride = moodOverride;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Raised when the senior taps the invitation a visitor brings (issue #37).</summary>
    public event EventHandler<EngagementInvitation>? InvitationAccepted;

    /// <summary>Gets a value indicating whether a visitor's invitation is shown beneath the date: only beside the elephant.</summary>
    public bool ShowInvitation => ShowMascot && Invitation is not null;

    /// <summary>Gets the invitation as the first visitor says it.</summary>
    public string InvitationText => Invitation is null
        ? string.Empty
        : DashboardTamagotchiPresentation.GetInvitationText(Visitors.Count > 0 ? Visitors[0] : null, Invitation.Text);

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

    /// <summary>Gets the landscape behind the elephant: a meadow while it is happy, a desert otherwise (issue #79).</summary>
    public TamagotchiScene Scene => TamagotchiLandscape.For(Mood);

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
            var next = await _tamagotchi.GetStatusAsync();

            // The demo mood only replaces what is shown; the real activity and its data stay untouched (issue #73).
            if (_moodOverride is not null)
            {
                next = _moodOverride.Apply(next);
            }

            // A status read again holds a new list of categories, so it is compared by content: the same mood must not
            // notify every bound property and rebuild the feed overview on each appearance of the start page (issue #54).
            if (!TamagotchiStatus.AreEquivalent(Status, next))
            {
                Status = next;
            }

            _sceneState?.SetScene(Scene);

            ResolveVisitors();
        }
        catch (Exception ex)
        {
            // The elephant is a friendly extra: it keeps its last mood, or stays away, and the start page stays usable.
            Logger.LogError(ex, "Reading the elephant's mood failed");
        }
    }

    /// <summary>
    /// Shows the invitation of something waiting, e.g. an open game or a check-in (issue #37); a visitor comes to bring it.
    /// </summary>
    public void SetInvitation(EngagementInvitation? value)
    {
        Invitation = value;
        if (Status is not null)
        {
            ResolveVisitors();
        }
    }

    /// <summary>Accepts the shown invitation.</summary>
    [RelayCommand]
    private void AcceptInvitation()
    {
        if (Invitation is { } accepted)
        {
            InvitationAccepted?.Invoke(this, accepted);
        }
    }

    private void ResolveVisitors()
    {
        var next = SocialVisitorPolicy.Resolve(Status, Scene, _timeProvider.GetUtcNow(), _demo?.IsEnabled == true, Invitation is not null);
        if (!Visitors.SequenceEqual(next))
        {
            Visitors = next;
        }
    }

    /// <summary>Opens or closes the feed overview.</summary>
    [RelayCommand]
    private void ToggleFeed() => IsFeedOpen = !IsFeedOpen && HasStatus;

    /// <summary>Closes the feed overview.</summary>
    [RelayCommand]
    private void CloseFeed() => IsFeedOpen = false;
}
