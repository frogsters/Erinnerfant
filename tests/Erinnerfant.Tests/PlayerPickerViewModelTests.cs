using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the level choice on the "Wer spielt?" screen (issue #56).</summary>
public sealed class PlayerPickerViewModelTests
{
    private static readonly ActivePlayer Maria = new(PlayerKind.MainUser, "Maria", null);
    private static readonly ActivePlayer Guest = new(PlayerKind.Guest, "Gast", null);
    private readonly FakePlayers _players = new();
    private readonly List<ActivePlayer> _chosen = [];

    [Fact]
    public async Task Show_PreselectsTheRecommendedLevelAndOffersTheLevelsUpToTheMaximum()
    {
        var picker = CreatePicker(recommended: 4, max: 6);

        await picker.ShowAsync(canCancel: false, offerLevel: true);

        Assert.True(picker.IsVisible);
        Assert.True(picker.IsLevelSelectorVisible);
        Assert.Equal(4, picker.SelectedLevel);
        Assert.Equal(6, picker.MaxSelectableLevel);
        Assert.Equal("Stufe 4", picker.SelectedLevelText);
        Assert.Equal("Empfohlen: Stufe 4", picker.RecommendedLevelText);
        Assert.Equal(4, picker.ChosenLevel);
    }

    [Fact]
    public async Task TheStepper_ChangesTheLevelBetweenOneAndTheMaximum()
    {
        var picker = CreatePicker(recommended: 2, max: 3);
        await picker.ShowAsync(canCancel: false, offerLevel: true);

        picker.IncreaseLevelCommand.Execute(null);
        Assert.Equal(3, picker.SelectedLevel);
        Assert.False(picker.IncreaseLevelCommand.CanExecute(null));
        picker.IncreaseLevelCommand.Execute(null);
        Assert.Equal(3, picker.SelectedLevel);

        picker.DecreaseLevelCommand.Execute(null);
        picker.DecreaseLevelCommand.Execute(null);
        Assert.Equal(1, picker.SelectedLevel);
        Assert.False(picker.DecreaseLevelCommand.CanExecute(null));
        picker.DecreaseLevelCommand.Execute(null);
        Assert.Equal(1, picker.SelectedLevel);
        Assert.True(picker.IncreaseLevelCommand.CanExecute(null));
        Assert.Equal("Empfohlen: Stufe 2", picker.RecommendedLevelText);
    }

    [Fact]
    public async Task ChoosingTheMainUser_ContinuesWithThePlayerAndTheAdjustedLevel()
    {
        var picker = CreatePicker(recommended: 3, max: 5);
        await picker.ShowAsync(canCancel: false, offerLevel: true);
        picker.IncreaseLevelCommand.Execute(null);

        await picker.ChooseMainUserCommand.ExecuteAsync(null);

        Assert.Equal([Maria], _chosen);
        Assert.Equal(Maria, _players.Current);
        Assert.False(picker.IsVisible);
        Assert.Equal(4, picker.ChosenLevel);
    }

    [Fact]
    public async Task AGuest_PlaysTheShownLevelAndStaysAGuest()
    {
        var picker = CreatePicker(recommended: 3, max: 5);
        await picker.ShowAsync(canCancel: false, offerLevel: true);
        picker.DecreaseLevelCommand.Execute(null);
        picker.DecreaseLevelCommand.Execute(null);

        picker.ChooseGuestCommand.Execute(null);
        await picker.SkipGuestAgeCommand.ExecuteAsync(null);

        Assert.Equal([Guest], _chosen);
        Assert.Equal(PlayerKind.Guest, _players.Current?.Kind);
        Assert.Equal(1, picker.ChosenLevel);
    }

    [Fact]
    public async Task AChangeInTheMiddleOfAGame_OffersNoLevel()
    {
        var picker = CreatePicker(recommended: 3, max: 5);
        await picker.ShowAsync(canCancel: false, offerLevel: true);
        Assert.True(picker.IsLevelSelectorVisible);

        await picker.ShowAsync(canCancel: true);

        Assert.True(picker.IsVisible);
        Assert.True(picker.CanCancel);
        Assert.False(picker.IsLevelSelectorVisible);
        Assert.Null(picker.ChosenLevel);
        picker.ChooseGuestCommand.Execute(null);
        await picker.SkipGuestAgeCommand.ExecuteAsync(null);
        Assert.Equal([Guest], _chosen);
        Assert.Null(picker.ChosenLevel);
    }

    [Fact]
    public async Task OnlyLevelOneUnlocked_HidesTheStepper()
    {
        var picker = CreatePicker(recommended: 1, max: 1);

        await picker.ShowAsync(canCancel: false, offerLevel: true);

        Assert.False(picker.IsLevelSelectorVisible);
        Assert.Null(picker.ChosenLevel);
    }

    [Fact]
    public async Task ARecommendationAboveTheMaximum_IsLimitedToTheMaximum()
    {
        var picker = CreatePicker(recommended: 9, max: 4);

        await picker.ShowAsync(canCancel: false, offerLevel: true);

        Assert.Equal(4, picker.SelectedLevel);
        Assert.Equal("Empfohlen: Stufe 4", picker.RecommendedLevelText);
    }

    [Fact]
    public async Task AGameWithoutLevels_NeverOffersALevel()
    {
        var picker = new PlayerPickerViewModel(_players, Chosen, () => Task.CompletedTask);

        await picker.ShowAsync(canCancel: true, offerLevel: true);

        Assert.True(picker.IsVisible);
        Assert.False(picker.IsLevelSelectorVisible);
        Assert.Null(picker.ChosenLevel);
    }

    [Fact]
    public async Task ARecommendationThatCannotBeRead_StillShowsThePlayersWithoutALevel()
    {
        var picker = new PlayerPickerViewModel(_players, Chosen, null, _ => throw new InvalidOperationException("no data"), NullLogger.Instance);

        await picker.ShowAsync(canCancel: false, offerLevel: true);

        Assert.True(picker.IsVisible);
        Assert.False(picker.IsLevelSelectorVisible);
        Assert.Equal("Maria", picker.MainUserName);
    }

    [Fact]
    public async Task ACancelledRead_IsNotSwallowed()
    {
        var picker = new PlayerPickerViewModel(_players, Chosen, null, _ => throw new OperationCanceledException(), NullLogger.Instance);

        await Assert.ThrowsAsync<OperationCanceledException>(() => picker.ShowAsync(canCancel: false, offerLevel: true));
        Assert.False(picker.IsVisible);
    }

    private PlayerPickerViewModel CreatePicker(int recommended, int max) => new(
        _players,
        Chosen,
        () => Task.CompletedTask,
        _ => Task.FromResult(new QuizRecommendation(QuizType.Stroop, recommended, max, false, default)),
        NullLogger.Instance);

    private Task Chosen(ActivePlayer player)
    {
        _chosen.Add(player);
        return Task.CompletedTask;
    }

    private sealed class FakePlayers : IPlayerService
    {
        public event EventHandler? PlayerChanged;

        public ActivePlayer? Current { get; private set; }

        public Task<PlayerChoices> GetChoicesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new PlayerChoices(Maria, Guest));

        public void Select(ActivePlayer player)
        {
            Current = player;
            PlayerChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
