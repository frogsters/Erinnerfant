using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The unified "Wer spielt?" screen in front of every game (issue #26): a large photo tile of the main user and a guest
/// tile. Shown again when the player changes in the middle of a session.
/// </summary>
public sealed partial class PlayerPickerViewModel : ObservableObject
{
    private readonly IPlayerService _players;
    private readonly Func<ActivePlayer, Task> _chosen;
    private readonly Func<Task>? _cancel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MainUserName), nameof(MainUserPhoto), nameof(MainUserHasPhoto), nameof(MainUserShowsInitials), nameof(MainUserInitials), nameof(MainUserDescription))]
    private ActivePlayer? mainUser;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GuestName), nameof(GuestDescription))]
    private ActivePlayer? guest;

    [ObservableProperty]
    private bool isVisible;

    [ObservableProperty]
    private bool canCancel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerPickerViewModel"/> class.
    /// </summary>
    /// <param name="players">The player service.</param>
    /// <param name="chosen">Continues the game with the chosen player, who is already active.</param>
    /// <param name="cancel">Closes the screen without a change, or <c>null</c> if it cannot be closed.</param>
    public PlayerPickerViewModel(IPlayerService players, Func<ActivePlayer, Task> chosen, Func<Task>? cancel = null)
    {
        _players = players;
        _chosen = chosen;
        _cancel = cancel;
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

    /// <summary>Loads the tiles and shows the screen.</summary>
    /// <param name="canCancel">Whether the screen can be closed without a choice, e.g. in the middle of a session.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    public async Task ShowAsync(bool canCancel, CancellationToken cancellationToken = default)
    {
        var choices = await _players.GetChoicesAsync(cancellationToken);
        MainUser = choices.MainUser;
        Guest = choices.Guest;
        CanCancel = canCancel && _cancel is not null;
        IsVisible = true;
    }

    /// <summary>The main user plays.</summary>
    [RelayCommand]
    private Task ChooseMainUserAsync() => MainUser is null ? Task.CompletedTask : ChooseAsync(MainUser);

    /// <summary>A guest plays.</summary>
    [RelayCommand]
    private Task ChooseGuestAsync() => Guest is null ? Task.CompletedTask : ChooseAsync(Guest);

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
}
