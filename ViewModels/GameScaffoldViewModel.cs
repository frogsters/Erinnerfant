using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.ViewModels;

/// <summary>What the overlay layer of the shared game frame shows on top of the game (issue #136, DESIGN.md 13.5).</summary>
public enum GameScaffoldOverlay
{
    /// <summary>No scaffold overlay; the game, its briefing or "Wer spielt?" may still be visible.</summary>
    None,

    /// <summary>The help overlay opened by "?": the briefing text with "Vorlesen".</summary>
    Help,

    /// <summary>The pause overlay opened by back: "Weiterspielen", "Später weiter", "Spieler wechseln", "Beenden".</summary>
    Pause
}

/// <summary>
/// The part of a game view model the shared <see cref="GameScaffoldViewModel"/> talks to (issue #136): the current
/// stage, pausing and resuming the round while an overlay covers it, and "Spieler wechseln".
/// </summary>
public interface IGameScaffoldClient
{
    /// <summary>Gets a value indicating whether the briefing before the round is shown.</summary>
    bool IsBriefing { get; }

    /// <summary>Gets a value indicating whether a round is running.</summary>
    bool IsPlaying { get; }

    /// <summary>Gets a value indicating whether the round is finished and the result is shown.</summary>
    bool IsFinished { get; }

    /// <summary>Gets a value indicating whether "Wer spielt?" covers the game.</summary>
    bool IsPlayerPickerVisible { get; }

    /// <summary>Gets a value indicating whether the briefing text is read aloud right now.</summary>
    bool IsReading { get; }

    /// <summary>Gets the briefing text of the current level, shown in the help overlay.</summary>
    string HelpText { get; }

    /// <summary>Pauses clocks and timed steps while an overlay covers the game.</summary>
    void PauseForOverlay();

    /// <summary>Continues the round after an overlay closed.</summary>
    void ResumeAfterOverlay();

    /// <summary>Asks "Wer spielt?" again.</summary>
    Task SwitchPlayerAsync();

    /// <summary>Gets a value indicating whether "Wer spielt?" can be closed without choosing.</summary>
    bool CanCancelPlayerPicker { get; }

    /// <summary>Closes "Wer spielt?" without changing the player.</summary>
    Task CancelPlayerPickerAsync();
}

/// <summary>
/// State of the shared game frame (issue #136): the status pill, the help and pause overlays, the exit actions in
/// the pause overlay and, depending on <see cref="IGameExitPlacementPolicy"/>, also in the footer, and the back
/// handling shared by the header arrow and the Android back button.
/// </summary>
public sealed partial class GameScaffoldViewModel : ObservableObject
{
    private readonly IGameScaffoldClient _client;
    private readonly IGameExitPlacementPolicy _exitPlacement;
    private readonly ISettingsService _settings;
    private readonly Func<Task> _leave;
    private readonly Func<Task>? _continueLater;
    private readonly Func<Task> _endGame;
    private readonly Action _readAloud;

    [ObservableProperty]
    private GameScaffoldOverlay overlay;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameScaffoldViewModel"/> class.
    /// </summary>
    /// <param name="client">The game.</param>
    /// <param name="gameTitle">The name of the game shown in the header.</param>
    /// <param name="leave">Leaves the page; used when no round is running.</param>
    /// <param name="endGame">Ends the round early (asks for the optional reason as before).</param>
    /// <param name="readAloud">Reads the briefing text aloud or stops reading.</param>
    /// <param name="exitPlacement">Decides whether the exit actions are also shown in the footer.</param>
    /// <param name="settings">Supplies the button presentation.</param>
    /// <param name="continueLater">Keeps the game for later and leaves, or <c>null</c> for games that do not save rounds.</param>
    /// <param name="playerPickerCanCancel">Whether "Wer spielt?" can be closed without choosing.</param>
    public GameScaffoldViewModel(
        IGameScaffoldClient client,
        string gameTitle,
        Func<Task> leave,
        Func<Task> endGame,
        Action readAloud,
        IGameExitPlacementPolicy exitPlacement,
        ISettingsService settings,
        Func<Task>? continueLater = null)
    {
        _client = client;
        GameTitle = gameTitle;
        _leave = leave;
        _endGame = endGame;
        _readAloud = readAloud;
        _exitPlacement = exitPlacement;
        _settings = settings;
        _continueLater = continueLater;
        BackCommand = new AsyncRelayCommand(HandleBackAsync);
        _settings.Changed += OnSettingsChanged;
    }

    /// <summary>Gets or sets the name of the game shown in the header.</summary>
    [ObservableProperty]
    private string gameTitle = string.Empty;

    /// <summary>Gets the command of the header back arrow and the Android back button.</summary>
    public ICommand BackCommand { get; }

    /// <summary>Gets or sets the short status shown in the header pill, e.g. "Stufe 2 · Frage 1 von 4".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusText))]
    private string statusText = string.Empty;

    /// <summary>Gets a value indicating whether the status pill is shown.</summary>
    public bool HasStatusText => !string.IsNullOrWhiteSpace(StatusText);

    /// <summary>Gets a value indicating whether the help overlay is shown.</summary>
    public bool IsHelpVisible => Overlay == GameScaffoldOverlay.Help;

    /// <summary>Gets a value indicating whether the pause overlay is shown.</summary>
    public bool IsPauseVisible => Overlay == GameScaffoldOverlay.Pause;

    /// <summary>Gets the help text: the briefing of the current level, or a short fallback before a round exists.</summary>
    public string HelpText => string.IsNullOrWhiteSpace(_client.HelpText) ? AppResources.GameScaffoldHelpFallback : _client.HelpText;

    /// <summary>Gets the label of the read-aloud button of the help overlay.</summary>
    public string ReadAloudText => _client.IsReading ? AppResources.PuzzleStopReadingButton : AppResources.PuzzleReadAloudButton;

    /// <summary>Gets a value indicating whether the game can be kept for later.</summary>
    public bool CanContinueLater => _continueLater is not null;

    /// <summary>Gets a value indicating whether the pause overlay explains that the game stays saved.</summary>
    public string PauseMessage => CanContinueLater ? AppResources.GameScaffoldPauseSavedMessage : AppResources.GameScaffoldPauseShortMessage;

    /// <summary>Gets the button presentation chosen in the settings.</summary>
    public ButtonPresentation ButtonPresentation => _settings.Current.ButtonPresentation;

    /// <summary>
    /// Gets a value indicating whether "Später weiter" and "Beenden" are also shown in the footer: while a round runs
    /// and the assessment of "Handy-Erfahrung" is not at the most experienced level.
    /// </summary>
    public bool ShowsExitActionsInFooter => _client.IsPlaying && _exitPlacement.ShowsExitActionsInFooter;

    /// <summary>Gets a value indicating whether "Später weiter" is shown in the footer.</summary>
    public bool ShowsContinueLaterInFooter => ShowsExitActionsInFooter && CanContinueLater;

    /// <summary>Raised when the header height may have changed because the text size changed.</summary>
    public event EventHandler? TextScaleChanged;

    partial void OnOverlayChanged(GameScaffoldOverlay value)
    {
        OnPropertyChanged(nameof(IsHelpVisible));
        OnPropertyChanged(nameof(IsPauseVisible));
        OnPropertyChanged(nameof(HelpText));
        OnPropertyChanged(nameof(ReadAloudText));
    }

    /// <summary>Refreshes the state that depends on the game stage. Called by the game when its stage changes.</summary>
    public void RefreshFromGame()
    {
        if (Overlay == GameScaffoldOverlay.Pause && !_client.IsPlaying)
        {
            Overlay = GameScaffoldOverlay.None;
        }

        OnPropertyChanged(nameof(ShowsExitActionsInFooter));
        OnPropertyChanged(nameof(ShowsContinueLaterInFooter));
        OnPropertyChanged(nameof(HelpText));
        OnPropertyChanged(nameof(ReadAloudText));
    }

    /// <summary>Refreshes the read-aloud label.</summary>
    public void RefreshReading() => OnPropertyChanged(nameof(ReadAloudText));

    /// <summary>
    /// Handles back from the header arrow or the Android back button. Closes the top overlay first; while a round runs
    /// it opens the pause overlay; otherwise it leaves the page.
    /// </summary>
    public async Task HandleBackAsync()
    {
        if (_client.IsPlayerPickerVisible)
        {
            if (_client.CanCancelPlayerPicker)
            {
                // Back behaves like the cancel button of "Wer spielt?".
                await _client.CancelPlayerPickerAsync();
                return;
            }

            if (!_client.IsPlaying)
            {
                // The first "Wer spielt?" cannot be cancelled: back leaves the game, as before.
                await _leave();
            }

            return;
        }

        switch (Overlay)
        {
            case GameScaffoldOverlay.Help:
                await CloseHelpAsync();
                return;
            case GameScaffoldOverlay.Pause:
                await ResumeAsync();
                return;
        }

        if (_client.IsPlaying)
        {
            _client.PauseForOverlay();
            Overlay = GameScaffoldOverlay.Pause;
            return;
        }

        await _leave();
    }

    [RelayCommand]
    private void OpenHelp()
    {
        if (Overlay == GameScaffoldOverlay.Pause)
        {
            return;
        }

        if (_client.IsPlaying)
        {
            _client.PauseForOverlay();
        }

        Overlay = GameScaffoldOverlay.Help;
    }

    [RelayCommand]
    private Task CloseHelpAsync()
    {
        Overlay = GameScaffoldOverlay.None;
        if (_client.IsPlaying && !_client.IsPlayerPickerVisible)
        {
            _client.ResumeAfterOverlay();
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task ResumeAsync()
    {
        Overlay = GameScaffoldOverlay.None;
        if (_client.IsPlaying && !_client.IsPlayerPickerVisible)
        {
            _client.ResumeAfterOverlay();
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private void ReadAloud() => _readAloud();

    [RelayCommand]
    private async Task ContinueLaterAsync()
    {
        if (_continueLater is null)
        {
            return;
        }

        Overlay = GameScaffoldOverlay.None;
        await _continueLater();
    }

    [RelayCommand]
    private async Task EndGameAsync()
    {
        Overlay = GameScaffoldOverlay.None;
        await _endGame();
    }

    [RelayCommand]
    private async Task SwitchPlayerAsync()
    {
        Overlay = GameScaffoldOverlay.None;
        await _client.SwitchPlayerAsync();
    }

    private void OnSettingsChanged(object? sender, AppSettings e)
    {
        OnPropertyChanged(nameof(ButtonPresentation));
        TextScaleChanged?.Invoke(this, EventArgs.Empty);
    }
}
