using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The calm, persistent player bar at the top of every game (issue #26): photo or initials and name of the active player
/// and a button to switch the player, which asks "Wer spielt?" again.
/// </summary>
public sealed partial class PlayerBarViewModel : ObservableObject
{
    private readonly Func<Task> _switchPlayer;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(Initials), nameof(PhotoPath), nameof(HasPhoto), nameof(ShowsInitials), nameof(HasPlayer), nameof(AccessibleText))]
    private ActivePlayer? player;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerBarViewModel"/> class.
    /// </summary>
    /// <param name="switchPlayer">Asks "Wer spielt?" again.</param>
    public PlayerBarViewModel(Func<Task> switchPlayer)
    {
        _switchPlayer = switchPlayer;
    }

    /// <summary>Gets a value indicating whether a player was chosen.</summary>
    public bool HasPlayer => Player is not null;

    /// <summary>Gets the name of the active player.</summary>
    public string Name => Player?.DisplayName ?? string.Empty;

    /// <summary>Gets the initials shown without a photo.</summary>
    public string Initials => Player?.Initials ?? string.Empty;

    /// <summary>Gets the path of the player's photo, or <c>null</c>.</summary>
    public string? PhotoPath => Player?.PhotoPath;

    /// <summary>Gets a value indicating whether the photo is shown.</summary>
    public bool HasPhoto => Player?.HasPhoto == true;

    /// <summary>Gets a value indicating whether the initials are shown instead of a photo.</summary>
    public bool ShowsInitials => HasPlayer && !HasPhoto;

    /// <summary>Gets the text screen readers read for the bar.</summary>
    public string AccessibleText => string.Format(CultureInfo.CurrentCulture, AppResources.PlayerBarDescriptionFormat, Name);

    /// <summary>Asks "Wer spielt?" again.</summary>
    [RelayCommand]
    private Task SwitchAsync() => _switchPlayer();
}
