using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.ViewModels;

// The eight games in the shared game frame (issue #136). Each game keeps its rules; this file only connects it to
// the scaffold: status pill, pausing while an overlay covers the game, and "Spieler wechseln".

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class StroopViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? ProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseRound();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeRound();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.StroopTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), ReadBriefing, exitPlacement, _settings);
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class SimonSaysViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? ProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseRound();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeRound();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.SimonSaysTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), ReadBriefing, exitPlacement, _settings);
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class ReactionTestViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? ProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseRound();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeRound();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.ReactionTestTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), ReadBriefing, exitPlacement, _settings);
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class DrawingViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? ProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseRound();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeRound();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.DrawingTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), ReadBriefing, exitPlacement, _settings);
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class RecallQuizViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [IsPlaying ? ProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay() => StopReading();

    void IGameScaffoldClient.ResumeAfterOverlay()
    {
    }

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.RecallQuizTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), ReadAloud, exitPlacement, _settings);
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class ImagePuzzleViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? CorrectText : null, IsPlaying ? TimeText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseClock();
    }

    void IGameScaffoldClient.ResumeAfterOverlay()
    {
        if (IsPlaying)
        {
            ResumeClock();
        }
    }

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.PuzzleTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), () => ReadBriefingCommand.Execute(null), exitPlacement, _settings,
            () => ContinueLaterCommand.ExecuteAsync(null));
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class FindHugoViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? TimeText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseClock();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeClock();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.FindHugoTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), () => ReadBriefingCommand.Execute(null), exitPlacement, _settings,
            () => ContinueLaterCommand.ExecuteAsync(null));
}

/// <inheritdoc cref="IGameScaffoldHost"/>
public sealed partial class DiceQuizViewModel : IGameScaffoldClient, IGameScaffoldHost
{
    /// <summary>Gets the state of the shared game frame.</summary>
    public GameScaffoldViewModel Scaffold { get; private set; } = null!;

    /// <inheritdoc />
    public IEnumerable<string?> StatusParts => [LevelText, IsPlaying ? TimeText : null, IsPlaying ? QuestionProgressText : null];

    bool IGameScaffoldClient.IsPlayerPickerVisible => PlayerPicker.IsVisible;

    bool IGameScaffoldClient.CanCancelPlayerPicker => PlayerPicker.CanCancel;

    string IGameScaffoldClient.HelpText => BriefingText;

    void IGameScaffoldClient.PauseForOverlay()
    {
        StopReading();
        PauseClock();
    }

    void IGameScaffoldClient.ResumeAfterOverlay() => ResumeClock();

    Task IGameScaffoldClient.SwitchPlayerAsync() => SwitchPlayerAsync();

    Task IGameScaffoldClient.CancelPlayerPickerAsync() => PlayerPicker.CancelCommand.ExecuteAsync(null);

    private void AttachScaffold(IGameExitPlacementPolicy? exitPlacement) =>
        Scaffold = GameScaffoldHost.Attach(this, this, AppResources.DiceQuizTitle, () => LeaveCommand.ExecuteAsync(null),
            () => EndGameCommand.ExecuteAsync(null), () => ReadBriefingCommand.Execute(null), exitPlacement, _settings,
            () => ContinueLaterCommand.ExecuteAsync(null));
}
