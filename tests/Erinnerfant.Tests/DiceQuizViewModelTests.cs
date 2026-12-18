using Erinnerfant.Models;
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Threading;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers answering by tapping suggestions in the "Durchgerüttelt" (issue #35).</summary>
public sealed partial class DiceQuizViewModelTests : IAsyncDisposable
{
    private readonly TestDatabase _db = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly DiceQuizEngine _engine;
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();

    public DiceQuizViewModelTests()
    {
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);
        _engine = new DiceQuizEngine(matching, _db.ProfileAnswers, _db.DiceQuizRounds, new FixedRandomProvider(0.42), TimeProvider.System, NullLogger<DiceQuizEngine>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Briefing_IsNotReadAloudByItself_WhenAutomaticReadingIsOff()
    {
        var vm = CreateViewModel();
        vm.Initialize(1);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        Assert.True(vm.IsBriefing);
        Assert.Empty(_speech.Spoken);

        await vm.ReadBriefingCommand.ExecuteAsync(null);

        Assert.Equal([vm.BriefingText], _speech.Spoken);
    }

    [Fact]
    public async Task Briefing_IsReadAloudByItself_WhenAutomaticReadingIsOn()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        var vm = CreateViewModel();
        vm.Initialize(1);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        Assert.True(vm.IsBriefing);
        Assert.Equal([vm.BriefingText], _speech.Spoken);
    }

    private DiceQuizViewModel CreateViewModel(IAudioClipPlayer? audio = null, IGameImageStore? images = null, IAdaptiveEngine? adaptive = null) => new(
        _engine,
        adaptive ?? new AdaptiveStub(),
        new ScoringStub(),
        _db.GameSessions,
        new PlayerStub(),
        images ?? new ImageStub(),
        _speech,
        _settings,
        audio ?? new UnsupportedAudioClipPlayer(),
        new InvitationStub(),
        _navigation,
        _dialogs,
        new DispatcherStub(),
        new VoiceInputViewModel(new SpeechToTextStub(), new FakeFeatureFlagService()),
        TimeProvider.System,
        NullLogger<DiceQuizViewModel>.Instance);

    /// <summary>Starts a round of <paramref name="level"/> as guest and plays until the given stage is reached.</summary>
    private async Task<DiceQuizViewModel> StartAsync(int level, bool mainUser = false, IAudioClipPlayer? audio = null, IGameImageStore? images = null)
    {
        var vm = CreateViewModel(audio, images);
        vm.Initialize(level);
        await vm.LoadCommand.ExecuteAsync(null);
        if (mainUser)
        {
            await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
        }
        else
        {
            vm.PlayerPicker.ChooseGuestCommand.Execute(null);
            await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);
        }
        Assert.True(vm.IsBriefing);
        await vm.StartCommand.ExecuteAsync(null);
        await vm.ContinueCommand.ExecuteAsync(null);
        Assert.True(vm.IsAsking);
        return vm;
    }

    [Fact]
    public async Task Leave_WhileAsking_BackToTheGameStays()
    {
        var vm = await StartAsync(1);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal((AppResources.GameLeaveTitle, AppResources.GameLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsAsking);
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task Leave_Confirmed_KeepsTheOpenGameAndLeavesOnce()
    {
        var vm = await StartAsync(1);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.DiceQuiz));
    }

    [Fact]
    public async Task Leave_OnTheResult_LeavesWithoutAsking()
    {
        var vm = await StartAsync(1);
        await AnswerQuestionsAsync(vm);
        var wanted = vm.Round!.Items[0].Name;
        await ((IAsyncRelayCommand)vm.Options.Single(o => o.Text == wanted).ChooseCommand).ExecuteAsync(null);
        Assert.True(vm.IsFinished);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task Leave_OnTheBriefing_LeavesWithoutAsking()
    {
        var vm = CreateViewModel();
        vm.Initialize(1);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);
        Assert.True(vm.IsBriefing);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task ContinueLater_DoesNotAskTheBackButtonQuestion()
    {
        var vm = await StartAsync(1);

        await vm.ContinueLaterCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    private static async Task AnswerQuestionsAsync(DiceQuizViewModel vm)
    {
        while (vm.IsAsking)
        {
            if (vm.HasOptions)
            {
                await ((IAsyncRelayCommand)vm.Options[0].ChooseCommand).ExecuteAsync(null);
            }
            else
            {
                await vm.SkipQuestionCommand.ExecuteAsync(null);
            }
        }
    }

    [Fact]
    public async Task Suggestions_HideTheKeyboardFieldAndATapAnswersTheQuestion()
    {
        var vm = await StartAsync(1);
        while (vm.IsAsking && !vm.HasOptions)
        {
            await vm.SkipQuestionCommand.ExecuteAsync(null);
        }

        Assert.True(vm.IsAsking);
        Assert.True(vm.HasOptions);
        Assert.False(vm.ShowManualTextInput);
        Assert.False(vm.ShowSubmitButton);

        var index = vm.Round!.QuestionIndex;
        var option = vm.Options[0].Text;
        await ((IAsyncRelayCommand)vm.Options[0].ChooseCommand).ExecuteAsync(null);

        Assert.True(vm.Round.QuestionIndex > index || vm.IsRecalling);
        Assert.True(vm.HasFeedback);
        Assert.NotEqual(option, vm.AnswerText);
    }

    [Fact]
    public async Task OpenProfileQuestion_ShowsTheKeyboardField()
    {
        var vm = await StartAsync(1, mainUser: true);
        while (vm.IsAsking && vm.HasOptions)
        {
            await ((IAsyncRelayCommand)vm.Options[0].ChooseCommand).ExecuteAsync(null);
        }

        Assert.True(vm.IsAsking);

        Assert.False(vm.HasOptions);
        Assert.True(vm.ShowManualTextInput);
        Assert.True(vm.ShowSubmitButton);
    }

    [Fact]
    public async Task RecallOfOneItem_ATapOnASuggestionFinishesTheRound()
    {
        var vm = await StartAsync(1);
        await AnswerQuestionsAsync(vm);

        Assert.True(vm.IsRecalling);
        Assert.Single(vm.Round!.Items);
        Assert.True(vm.HasOptions);
        Assert.False(vm.ShowManualTextInput);
        Assert.False(vm.ShowSubmitButton);

        var wanted = vm.Round.Items[0].Name;
        await ((IAsyncRelayCommand)vm.Options.Single(o => o.Text == wanted).ChooseCommand).ExecuteAsync(null);

        Assert.True(vm.IsFinished);
    }

    [Fact]
    public async Task RecallOfSeveralItems_KeepsAnswerVisibleAfterEachTapAndSubmitsTheCollectedWords()
    {
        var vm = await StartAsync(5);
        await AnswerQuestionsAsync(vm);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        var first = vm.Round!.Items[0].Name;
        var second = vm.Round.Items[1].Name;
        await ((IAsyncRelayCommand)vm.Options.First(o => o.Text == first).ChooseCommand).ExecuteAsync(null);
        await ((IAsyncRelayCommand)vm.Options.First(o => o.Text == second).ChooseCommand).ExecuteAsync(null);

        Assert.False(vm.ShowManualTextInput);
        Assert.Equal($"{first} {second}", vm.AnswerText);
        Assert.True(vm.ShowSubmitButton);
        Assert.True(vm.ShowAnswerActions);
        Assert.Contains(nameof(DiceQuizViewModel.ShowSubmitButton), changed);
        Assert.Contains(nameof(DiceQuizViewModel.ShowAnswerActions), changed);

        await vm.SubmitAnswerCommand.ExecuteAsync(null);

        Assert.True(vm.IsFinished);
    }

    [Fact]
    public async Task RecallOfSeveralItems_TapsAreCollectedAndConfirmedWithSubmit()
    {
        var vm = await StartAsync(5);
        await AnswerQuestionsAsync(vm);

        Assert.True(vm.IsRecalling);
        Assert.True(vm.Round!.Items.Count > 1);
        Assert.False(vm.ShowManualTextInput);
        Assert.True(vm.IsCollectingItems);
        Assert.True(vm.ShowSubmitButton);
        Assert.True(vm.ShowAnswerActions);
        Assert.False(vm.HasCollectedAnswer);

        foreach (var item in vm.Round.Items)
        {
            await ((IAsyncRelayCommand)vm.Options.First(o => o.Text == item.Name).ChooseCommand).ExecuteAsync(null);
        }

        Assert.True(vm.IsRecalling);
        Assert.True(vm.HasCollectedAnswer);
        Assert.True(vm.ShowSubmitButton);
        Assert.Equal(string.Join(' ', vm.Round.Items.Select(i => i.Name)), vm.AnswerText);

        await vm.SubmitAnswerCommand.ExecuteAsync(null);

        Assert.True(vm.IsFinished);
    }

    [Fact]
    public async Task TheWerSpieltScreen_OffersTheRecommendedLevelAndStartsTheRoundOnTheChosenOne()
    {
        var vm = CreateViewModel(adaptive: new AdaptiveStub(level: 2, maxSelectableLevel: 5));

        await vm.LoadCommand.ExecuteAsync(null);

        var picker = vm.PlayerPicker;
        Assert.True(picker.IsLevelSelectorVisible);
        Assert.Equal(2, picker.SelectedLevel);
        Assert.Equal("Empfohlen: Stufe 2", picker.RecommendedLevelText);
        picker.IncreaseLevelCommand.Execute(null);
        await picker.ChooseMainUserCommand.ExecuteAsync(null);

        Assert.Equal("Stufe 3", vm.LevelText);
    }

    [Fact]
    public async Task ASwitchInTheMiddleOfTheGame_ShowsNoLevelChoice()
    {
        var vm = CreateViewModel(adaptive: new AdaptiveStub(level: 2, maxSelectableLevel: 5));
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);

        await vm.PlayerBar.SwitchCommand.ExecuteAsync(null);

        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.IsLevelSelectorVisible);
        Assert.Null(vm.PlayerPicker.ChosenLevel);
    }

    private sealed class AdaptiveStub(int level = 1, int maxSelectableLevel = 1) : IAdaptiveEngine
    {
        public Task<QuizRecommendation> RecommendAsync(QuizType quizType, CancellationToken cancellationToken = default) =>
            Task.FromResult(new QuizRecommendation(quizType, level, maxSelectableLevel, false, default));

        public Task<IReadOnlyDictionary<CognitiveDimension, double>> GetDimensionScoresAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<CognitiveDimension, double>>(new Dictionary<CognitiveDimension, double>());

        public Task<QuizType> ChooseQuizTypeAsync(IReadOnlyList<QuizType> available, CancellationToken cancellationToken = default) =>
            Task.FromResult(available[0]);
    }

    private sealed class ScoringStub : IScoringEngine
    {
        public Task<QuizRoundOutcome> RecordRoundAsync(QuizRoundResult result, CancellationToken cancellationToken = default) =>
            Task.FromResult(new QuizRoundOutcome(result.Score.ScoreValue, true, false, null));

        public Task<bool> RecordAbortAsync(QuizAbort abort, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<QuizHighScore?> GetPersonalBestAsync(QuizType quizType, CancellationToken cancellationToken = default) =>
            Task.FromResult<QuizHighScore?>(null);
    }

    private sealed class PlayerStub : IPlayerService
    {
        public event EventHandler? PlayerChanged;

        public ActivePlayer? Current { get; private set; }

        public Task<PlayerChoices> GetChoicesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new PlayerChoices(new ActivePlayer(PlayerKind.MainUser, "Maria", null), new ActivePlayer(PlayerKind.Guest, "Gast", null)));

        public void Select(ActivePlayer player)
        {
            Current = player;
            PlayerChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class ImageStub : IGameImageStore
    {
        public Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);

        public Task<string?> GetPoolPhotoFileAsync(PoolPhoto photo, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

        public Task<string?> GetArtFileAsync(string assetName, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }

    private sealed class SpeechStub : ITextToSpeechService
    {
        public Task<bool> SpeakAsync(string text, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class SpeechToTextStub : ISpeechToTextService
    {
        public Task<bool> RequestPermissionsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<SpeechRecognitionResult> ListenAsync(CultureInfo culture, IProgress<string>? partialResult = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class InvitationStub : IQuizInvitationService
    {
        public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class DispatcherStub : IUiDispatcher
    {
        public void Post(Action action)
        {
        }
    }
}
