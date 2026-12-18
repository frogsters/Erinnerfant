using Erinnerfant.Models;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers the flow of "Finde Hugo" (issue #28).</summary>
public sealed class FindHugoViewModelTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeUserPhotoPoolService _pool = new();
    private readonly FakeGameImageStore _images = new();
    private readonly CardService _cards;

    public FindHugoViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_AsksWhoIsPlayingWithoutAWayAround()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(FindHugoStage.ChoosingPlayer, vm.Stage);
        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.CanCancel);
    }

    [Fact]
    public async Task TheFirstLevel_ShowsFourFaceUpCardsWithPortraitsNamesAndTheBriefing()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        _pool.Contacts.Add(new PoolPhoto("content://contacts/1", PoolPhotoKind.ContactPhoto, "Josef Huber"));
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.Equal(FindHugoStage.Briefing, vm.Stage);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Josef Huber", vm.TargetName);
        Assert.Equal("Stufe 1: Finde Josef Huber", vm.BriefingHeadline);
        Assert.Equal(FindHugoBriefing.For(FindHugoLevelCatalog.Get(1), "Josef Huber"), vm.BriefingText);
        Assert.Equal((2, 2, 4), (vm.Columns, vm.Rows, vm.Cards.Count));
        Assert.All(vm.Cards, c => Assert.True(c.HasPhoto && c.Name.Length > 0));
        Assert.False(vm.ShowsBoard);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.FindHugo));

        await vm.ReadBriefingCommand.ExecuteAsync(null);
        Assert.Equal([vm.BriefingText], _speech.Spoken);

        vm.StartCommand.Execute(null);
        Assert.True(vm.ShowsBoard);
        Assert.All(vm.Cards, c => Assert.True(c.IsFaceUp));
    }

    [Fact]
    public async Task ManualLevels_WaitForKartenUmdrehenWithoutAnyTimeLimit()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        Assert.True(vm.IsMemorizing);
        Assert.True(vm.CanFlipByHand);
        _time.Advance(TimeSpan.FromMinutes(10));
        Assert.True(vm.IsMemorizing);
        Assert.All(vm.Cards, c => Assert.True(c.IsFaceUp));

        await vm.FlipCardsCommand.ExecuteAsync(null);

        Assert.True(vm.IsSearching);
        Assert.False(vm.CanFlipByHand);
        Assert.All(vm.Cards, c => Assert.True(c.IsFaceDown));
        Assert.Equal($"Wo ist {vm.TargetName}? Tippe auf die Karte.", vm.PromptText);
    }

    [Fact]
    public async Task TimedLevels_TurnTheCardsByThemselvesAfterThePreview()
    {
        var vm = CreateViewModel();
        vm.Initialize(6);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        Assert.True(vm.IsMemorizing);
        Assert.False(vm.CanFlipByHand);
        Assert.Equal("Merk dir die Karten – noch 15 Sekunden.", vm.PromptText);
        AdvanceSeconds(5);
        Assert.True(vm.IsMemorizing);
        Assert.Equal("Merk dir die Karten – noch 10 Sekunden.", vm.PromptText);

        AdvanceSeconds(10);

        Assert.True(vm.IsSearching);
        Assert.All(vm.Cards, c => Assert.True(c.IsFaceDown));
    }

    [Fact]
    public async Task FindingEveryCopy_RecordsTheScoreAndThePersonalBest()
    {
        var vm = CreateViewModel();
        vm.Initialize(3);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await vm.FlipCardsCommand.ExecuteAsync(null);
        var targets = vm.Cards.Where(c => c.Name == vm.TargetName).ToList();
        var other = vm.Cards.First(c => c.Name != vm.TargetName);
        Assert.Equal(2, targets.Count);

        _time.Advance(TimeSpan.FromSeconds(6));
        await vm.RevealCardCommand.ExecuteAsync(other);
        Assert.True(other.IsMissed && other.IsFaceUp);
        await vm.RevealCardCommand.ExecuteAsync(targets[0]);
        Assert.True(targets[0].IsFound);
        Assert.Equal($"Finde alle Karten von {vm.TargetName}: 1 von 2 gefunden.", vm.PromptText);
        await vm.RevealCardCommand.ExecuteAsync(targets[1]);

        Assert.Equal(FindHugoStage.Finished, vm.Stage);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(QuizType.FindHugo, score.QuizType);
        Assert.Equal(CognitiveDimension.ShortTermMemory, score.CognitiveDimension);
        Assert.Equal(3, score.DifficultyLevel);
        Assert.Equal(3, score.Moves);
        Assert.Equal(6, score.DurationSeconds, 3);
        Assert.True(score.IsCompleted);
        Assert.True(vm.IsNewPersonalBest);
        Assert.True(vm.HasNextLevel);
        Assert.All(vm.Cards, c => Assert.True(c.IsFaceUp));
        Assert.Null(await _db.GameSessions.GetAsync(QuizType.FindHugo));
        Assert.Contains(await _cards.GetVisibleCardsAsync(), c => c.CardType == ProactiveCardType.QuizInvitation);

        await vm.NextLevelCommand.ExecuteAsync(null);
        Assert.Equal("Stufe 4", vm.LevelText);
        await StartAndFinishAsync(vm);
        await vm.PlayAgainCommand.ExecuteAsync(null);
        Assert.Equal("Stufe 4", vm.LevelText);
    }

    [Fact]
    public async Task GuestRounds_AreNeverStored()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        _time.Advance(TimeSpan.FromSeconds(10));
        await StartAndFinishAsync(vm);

        Assert.True(vm.IsGuestResult);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task ContinueLater_KeepsTheSearchForTheNextVisit()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await vm.FlipCardsCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(8));
        var target = vm.Cards.First(c => c.Name == vm.TargetName);
        await vm.RevealCardCommand.ExecuteAsync(target);

        await vm.ContinueLaterCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
        var kept = await _db.GameSessions.GetAsync(QuizType.FindHugo);
        Assert.NotNull(kept);
        Assert.Equal(8, kept.ElapsedSeconds, 3);

        var next = CreateViewModel();
        await StartAsMainUserAsync(next);
        next.StartCommand.Execute(null);
        Assert.True(next.IsSearching);
        Assert.True(next.Cards[target.Index].IsFound);
        Assert.Equal(1, next.Cards.Count(c => c.IsFaceUp));
    }

    [Fact]
    public async Task EndingTheGame_RecordsAnAbortWithTheReason()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = "Zu schwer";

        await vm.EndGameCommand.ExecuteAsync(null);

        var abort = Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue));
        Assert.Equal(QuizType.FindHugo, abort.QuizType);
        Assert.Equal(AbortReason.TooHard, abort.AbortReason);
        Assert.Null(await _db.GameSessions.GetAsync(QuizType.FindHugo));
    }

    [Fact]
    public async Task ADamagedKeptGame_IsReplacedWithANotice()
    {
        await _db.GameSessions.SaveAsync(new GameSession
        {
            Id = Guid.NewGuid(),
            QuizType = QuizType.FindHugo,
            Player = PlayerKind.MainUser,
            DifficultyLevel = 2,
            BoardState = "broken",
            StartedAtUtc = Now.UtcDateTime,
            UpdatedAtUtc = Now.UtcDateTime
        });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.HasNotice);
        Assert.Equal(FindHugoStage.Briefing, vm.Stage);
    }

    [Fact]
    public async Task UnreadablePhotos_ShowTheInitials()
    {
        _pool.Contacts.Add(new PoolPhoto("content://contacts/9", PoolPhotoKind.ContactPhoto, "Anna Berger"));
        _images.Unreadable.Add("content://contacts/9");
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        var anna = vm.Cards.First(c => c.Name == "Anna Berger");
        Assert.False(anna.HasPhoto);
        Assert.Equal("AB", anna.Initials);
    }

    private void AdvanceSeconds(int seconds)
    {
        // The manual clock fires a timer once per advance, so the one-second ticks are advanced one by one.
        for (var i = 0; i < seconds; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
        }
    }

    [Fact]
    public async Task Leave_WhileMemorizingOrSearching_AsksWithTheOpenGameHint()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);
        await vm.FlipCardsCommand.ExecuteAsync(null);
        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(2, _dialogs.ConfirmCount);
        Assert.Equal((AppResources.GameLeaveTitle, AppResources.GameLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsSearching);
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task Leave_Confirmed_KeepsTheOpenGameAndLeavesOnce()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await vm.FlipCardsCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(6));

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
        var kept = await _db.GameSessions.GetAsync(QuizType.FindHugo);
        Assert.NotNull(kept);
        Assert.Equal(6, kept.ElapsedSeconds, 3);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Leave_OnTheBriefingOrTheResult_LeavesWithoutAsking()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        await vm.LeaveCommand.ExecuteAsync(null);

        var finished = CreateViewModel();
        await StartAsMainUserAsync(finished);
        await StartAndFinishAsync(finished);
        await finished.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(2, _navigation.BackCount);
    }

    [Fact]
    public async Task ContinueLater_DoesNotAskTheBackButtonQuestion()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        await vm.ContinueLaterCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task TheWerSpieltScreen_OffersTheRecommendedLevelAndStartsTheRoundOnTheChosenOne()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        var picker = vm.PlayerPicker;
        Assert.True(picker.IsLevelSelectorVisible);
        Assert.Equal(1, picker.SelectedLevel);
        Assert.Equal("Empfohlen: Stufe 1", picker.RecommendedLevelText);
        picker.IncreaseLevelCommand.Execute(null);
        picker.IncreaseLevelCommand.Execute(null);
        await picker.ChooseMainUserCommand.ExecuteAsync(null);

        Assert.Equal("Stufe 3", vm.LevelText);
    }

    [Fact]
    public async Task ASwitchInTheMiddleOfTheGame_ShowsNoLevelChoice()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        await vm.PlayerBar.SwitchCommand.ExecuteAsync(null);

        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.IsLevelSelectorVisible);
        Assert.Null(vm.PlayerPicker.ChosenLevel);
    }

    private static async Task StartAsMainUserAsync(FindHugoViewModel vm)
    {
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
    }

    private static async Task StartAndFinishAsync(FindHugoViewModel vm)
    {
        vm.StartCommand.Execute(null);
        await vm.FlipCardsCommand.ExecuteAsync(null);
        foreach (var card in vm.Cards.Where(c => c.Name == vm.TargetName).ToList())
        {
            await vm.RevealCardCommand.ExecuteAsync(card);
        }

        Assert.True(vm.IsFinished);
    }

    [Fact]
    public async Task Briefing_IsNotReadAloudByItself_WhenAutomaticReadingIsOff()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.IsBriefing);
        Assert.Empty(_speech.Spoken);

        await vm.ReadBriefingCommand.ExecuteAsync(null);

        Assert.Equal(vm.BriefingText, _speech.Spoken[^1]);
    }

    [Fact]
    public async Task Briefing_IsReadAloudByItself_WhenAutomaticReadingIsOn()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.IsBriefing);
        Assert.Equal([vm.BriefingText], _speech.Spoken);
    }

    private FindHugoViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        return new FindHugoViewModel(
            new FindHugoEngine(_pool, random, NullLogger<FindHugoEngine>.Instance),
            new AdaptiveEngine(_db.Scores, _db.QuizControls, random, _time),
            new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance),
            _db.GameSessions,
            new PlayerService(_db.People, NullLogger<PlayerService>.Instance),
            _images,
            _speech,
            _settings,
            new QuizInvitationService(_cards, _db.Scores, _features, _time),
            _navigation,
            _dialogs,
            new InlineUiDispatcher(),
            _time,
            NullLogger<FindHugoViewModel>.Instance);
    }
}
