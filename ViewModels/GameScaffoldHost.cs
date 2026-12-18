using System.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Implemented by the eight game view models so they can be put into the shared game frame (issue #136) with one
/// small block of code each.
/// </summary>
public interface IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    GameScaffoldViewModel Scaffold { get; }

    /// <summary>Gets the "Wer spielt?" screen of the game.</summary>
    PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets the parts of the status pill, e.g. level, progress and time; empty parts are left out.</summary>
    IEnumerable<string?> StatusParts { get; }
}

/// <summary>Builds the scaffold state of a game and keeps its status pill and overlays in sync with the game.</summary>
public static class GameScaffoldHost
{
    private static readonly HashSet<string> StatusProperties =
    [
        "Stage", "LevelText", "ProgressText", "QuestionProgressText", "CorrectText", "TimeText", "IsBriefing",
        "IsPlaying", "IsFinished", "BriefingText", "IsReading"
    ];

    /// <summary>Used when a game view model is created without the policy, e.g. in tests.</summary>
    private static readonly IGameExitPlacementPolicy DefaultPolicy = new GameExitPlacementPolicy(new DefaultProfileStore());

    /// <summary>Creates the scaffold state and subscribes it to the game and its "Wer spielt?" screen.</summary>
    /// <param name="game">The game view model.</param>
    /// <param name="client">The game as scaffold client.</param>
    /// <param name="title">The name of the game.</param>
    /// <param name="leave">Leaves the page.</param>
    /// <param name="endGame">Ends the round early.</param>
    /// <param name="readAloud">Reads the briefing aloud.</param>
    /// <param name="exitPlacement">The exit placement rule, or <c>null</c> for the default rule with the default profile.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="continueLater">Keeps the game for later, or <c>null</c> for short rounds.</param>
    public static GameScaffoldViewModel Attach(
        ViewModelBase game,
        IGameScaffoldClient client,
        string title,
        Func<Task> leave,
        Func<Task> endGame,
        Action readAloud,
        IGameExitPlacementPolicy? exitPlacement,
        ISettingsService settings,
        Func<Task>? continueLater = null)
    {
        var scaffold = new GameScaffoldViewModel(client, title, leave, endGame, readAloud, exitPlacement ?? DefaultPolicy, settings, continueLater);
        var host = (IGameScaffoldHost)game;
        game.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is null || StatusProperties.Contains(e.PropertyName))
            {
                Update(host, scaffold);
            }
        };
        host.PlayerPicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlayerPickerViewModel.IsVisible) && !host.PlayerPicker.IsVisible
                && client.IsPlaying && scaffold.Overlay == GameScaffoldOverlay.None)
            {
                // "Wer spielt?" was opened from the pause overlay and closed again: the round continues.
                client.ResumeAfterOverlay();
            }

            Update(host, scaffold);
        };
        return scaffold;
    }

    /// <summary>Joins the non-empty status parts with " · ".</summary>
    public static string JoinStatus(IEnumerable<string?> parts) =>
        string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

    private static void Update(IGameScaffoldHost host, GameScaffoldViewModel scaffold)
    {
        scaffold.StatusText = JoinStatus(host.StatusParts);
        scaffold.RefreshFromGame();
    }

    private sealed class DefaultProfileStore : ICapabilityProfileStore
    {
        public Models.CapabilityProfile Current => new();

        public bool HasSavedProfile => false;

        public void Save(Models.CapabilityProfile profile)
        {
        }
    }
}
