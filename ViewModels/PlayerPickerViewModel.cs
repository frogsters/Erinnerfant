using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The unified "Wer spielt?" screen in front of every game (issue #26): a large photo tile of the main user and a guest
/// tile. Shown again when the player changes in the middle of a session. Before a round of a game with levels it also
/// offers the level (issue #56): the recommended one of the adaptive engine is preselected and can be changed between 1
/// and the highest selectable level before a player is tapped.
/// </summary>
public sealed partial class PlayerPickerViewModel : ObservableObject
{
    private readonly IPlayerService _players;
    private readonly Func<ActivePlayer, Task> _chosen;
    private readonly Func<Task>? _cancel;
    private readonly Func<CancellationToken, Task<QuizRecommendation>>? _recommend;
    private readonly ILogger _logger;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MainUserName), nameof(MainUserPhoto), nameof(MainUserHasPhoto), nameof(MainUserShowsInitials), nameof(MainUserInitials), nameof(MainUserDescription))]
    private ActivePlayer? mainUser;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GuestName), nameof(GuestDescription))]
    private ActivePlayer? guest;

    [ObservableProperty]
    private bool isVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChoosingPlayer))]
    private bool isAskingGuestAge;

    [ObservableProperty]
    private string guestAge = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGuestAgeError))]
    private string guestAgeError = string.Empty;

    [ObservableProperty]
    private bool canCancel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedLevelText), nameof(ChosenLevel))]
    [NotifyCanExecuteChangedFor(nameof(DecreaseLevelCommand), nameof(IncreaseLevelCommand))]
    private int selectedLevel = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DecreaseLevelCommand), nameof(IncreaseLevelCommand))]
    private int maxSelectableLevel = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecommendedLevelText))]
    private int recommendedLevel = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChosenLevel))]
    private bool isLevelSelectorVisible;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerPickerViewModel"/> class.
    /// </summary>
    /// <param name="players">The player service.</param>
    /// <param name="chosen">Continues the game with the chosen player, who is already active.</param>
    /// <param name="cancel">Closes the screen without a change, or <c>null</c> if it cannot be closed.</param>
    /// <param name="recommend">Reads the level the adaptive engine recommends, or <c>null</c> for a game without levels.</param>
    /// <param name="logger">The logger, or <c>null</c> for none.</param>
    public PlayerPickerViewModel(
        IPlayerService players,
        Func<ActivePlayer, Task> chosen,
        Func<Task>? cancel = null,
        Func<CancellationToken, Task<QuizRecommendation>>? recommend = null,
        ILogger? logger = null)
    {
        _players = players;
        _chosen = chosen;
        _cancel = cancel;
        _recommend = recommend;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Gets the name on the main user's tile.</summary>
    public string MainUserName => MainUser?.DisplayName ?? string.Empty;

    /// <summary>Gets the main user's photo, or <c>null</c>.</summary>
    public string? MainUserPhoto => MainUser?.PhotoPath;

    /// <summary>Gets a value indicating whether the main user's tile shows a photo.</summary>
    public bool MainUserHasPhoto => MainUser?.HasPhoto == true;

    /// <summary>Gets a value indicating whether the main user's tile shows the initials.</summary>
    public bool MainUserShowsInitials => MainUser is not null && !MainUser.HasPhoto;

    /// <summary>Gets the main user's initials.</summary>
    public string MainUserInitials => MainUser?.Initials ?? string.Empty;

    /// <summary>Gets the screen reader text of the main user's tile.</summary>
    public string MainUserDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.PlayerChooseDescriptionFormat, MainUserName, AppResources.PlayerMainUserHint);

    /// <summary>Gets the name on the guest tile.</summary>
    public string GuestName => Guest?.DisplayName ?? AppResources.PlayerGuestName;

    /// <summary>Gets the screen reader text of the guest tile.</summary>
    public string GuestDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.PlayerChooseDescriptionFormat, GuestName, AppResources.PlayerGuestHint);

    /// <summary>Gets the text of the selected level, e.g. "Stufe 3".</summary>
    public string SelectedLevelText => string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleLevelFormat, SelectedLevel);

    /// <summary>Gets the hint on the level the adaptive engine recommends, e.g. "Empfohlen: Stufe 4".</summary>
    public string RecommendedLevelText => string.Format(CultureInfo.CurrentCulture, AppResources.PlayerLevelRecommendedFormat, RecommendedLevel);

    /// <summary>
    /// Gets the level the player picked on this screen, or <c>null</c> if the screen offers no level (a game switch in the
    /// middle of a session, a game without levels, or only level 1 available), so the game decides.
    /// </summary>
    public int? ChosenLevel => IsLevelSelectorVisible ? SelectedLevel : null;

    /// <summary>Gets a value indicating whether the player tiles are shown, i.e. the guest age is not being asked.</summary>
    public bool IsChoosingPlayer => !IsAskingGuestAge;

    /// <summary>Gets a value indicating whether the entered guest age is invalid.</summary>
    public bool HasGuestAgeError => !string.IsNullOrEmpty(GuestAgeError);

    /// <summary>Loads the tiles and shows the screen.</summary>
    /// <param name="canCancel">Whether the screen can be closed without a choice, e.g. in the middle of a session.</param>
    /// <param name="offerLevel">Whether the level can be chosen as well; only when a round of a game with levels starts.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    public async Task ShowAsync(bool canCancel, bool offerLevel = false, CancellationToken cancellationToken = default)
    {
        var choices = await _players.GetChoicesAsync(cancellationToken);
        await LoadLevelAsync(offerLevel, cancellationToken);
        MainUser = choices.MainUser;
        Guest = choices.Guest;
        CanCancel = canCancel && _cancel is not null;
        IsAskingGuestAge = false;
        IsVisible = true;
    }

    /// <summary>Selects the next lower level.</summary>
    [RelayCommand(CanExecute = nameof(CanDecreaseLevel))]
    private void DecreaseLevel() => SelectedLevel = Math.Max(1, SelectedLevel - 1);

    /// <summary>Selects the next higher level.</summary>
    [RelayCommand(CanExecute = nameof(CanIncreaseLevel))]
    private void IncreaseLevel() => SelectedLevel = Math.Min(MaxSelectableLevel, SelectedLevel + 1);

    private bool CanDecreaseLevel() => SelectedLevel > 1;

    private bool CanIncreaseLevel() => SelectedLevel < MaxSelectableLevel;

    /// <summary>The main user plays.</summary>
    [RelayCommand]
    private Task ChooseMainUserAsync() => MainUser is null ? Task.CompletedTask : ChooseAsync(MainUser);

    /// <summary>A guest plays: asks the guest's age first (issue #85).</summary>
    [RelayCommand]
    private void ChooseGuest()
    {
        if (Guest is null)
        {
            return;
        }

        GuestAge = string.Empty;
        GuestAgeError = string.Empty;
        IsAskingGuestAge = true;
    }

    /// <summary>Starts the guest's game with the entered age.</summary>
    [RelayCommand]
    private Task ConfirmGuestAgeAsync()
    {
        if (!IsAskingGuestAge || Guest is null)
        {
            return Task.CompletedTask;
        }

        if (!int.TryParse(GuestAge.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var age)
            || age is < PlayerAge.MinimumAge or > PlayerAge.MaximumAge)
        {
            GuestAgeError = AppResources.PlayerGuestAgeInvalid;
            return Task.CompletedTask;
        }

        IsAskingGuestAge = false;
        return ChooseAsync(Guest with { AgeYears = age });
    }

    /// <summary>Starts the guest's game without an age; the age stays unknown.</summary>
    [RelayCommand]
    private Task SkipGuestAgeAsync()
    {
        if (!IsAskingGuestAge || Guest is null)
        {
            return Task.CompletedTask;
        }

        IsAskingGuestAge = false;
        return ChooseAsync(Guest);
    }

    /// <summary>Closes the screen without a change.</summary>
    [RelayCommand]
    private Task CancelAsync()
    {
        if (!CanCancel || _cancel is null)
        {
            return Task.CompletedTask;
        }

        IsVisible = false;
        return _cancel();
    }

    private Task ChooseAsync(ActivePlayer player)
    {
        IsVisible = false;
        _players.Select(player);
        return _chosen(player);
    }

    /// <summary>
    /// Preselects the recommended level. If the recommendation cannot be read, the screen simply offers no level, so the
    /// game decides and the player is never stuck on this screen.
    /// </summary>
    private async Task LoadLevelAsync(bool offerLevel, CancellationToken cancellationToken)
    {
        IsLevelSelectorVisible = false;
        if (!offerLevel || _recommend is null)
        {
            return;
        }

        try
        {
            var recommendation = await _recommend(cancellationToken);
            MaxSelectableLevel = Math.Max(1, recommendation.MaxSelectableLevel);
            RecommendedLevel = Math.Clamp(recommendation.Level, 1, MaxSelectableLevel);
            SelectedLevel = RecommendedLevel;
            IsLevelSelectorVisible = MaxSelectableLevel > 1;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the recommended level failed");
        }
    }
}
