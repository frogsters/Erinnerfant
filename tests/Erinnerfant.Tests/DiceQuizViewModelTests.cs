using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Threading;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers answering by tapping suggestions in the "Durchgerüttelt" (issue #35).</summary>
public sealed class DiceQuizViewModelTests : IAsyncDisposable
{
    private readonly TestDatabase _db = new();
    private readonly DiceQuizEngine _engine;

    public DiceQuizViewModelTests()
    {
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);
        _engine = new DiceQuizEngine(matching, _db.ProfileAnswers, _db.DiceQuizRounds, new FixedRandomProvider(0.42), TimeProvider.System, NullLogger<DiceQuizEngine>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private DiceQuizViewModel CreateViewModel() => new(
        _engine,
        new AdaptiveStub(),
        new ScoringStub(),
        _db.GameSessions,
        new PlayerStub(),
        new ImageStub(),
        new SpeechStub(),
        new UnsupportedAudioClipPlayer(),
        new InvitationStub(),
        new NavigationStub(),
        new DialogStub(),
        new DispatcherStub(),
        new VoiceInputViewModel(new SpeechToTextStub(), new FakeFeatureFlagService()),
        TimeProvider.System,
        NullLogger<DiceQuizViewModel>.Instance);

    /// <summary>Starts a round of <paramref name="level"/> as guest and plays until the given stage is reached.</summary>
    private async Task<DiceQuizViewModel> StartAsync(int level, bool mainUser = false)
    {
        var vm = CreateViewModel();
        vm.Initialize(level);
        await vm.LoadCommand.ExecuteAsync(null);
        await (mainUser ? vm.PlayerPicker.ChooseMainUserCommand : vm.PlayerPicker.ChooseGuestCommand).ExecuteAsync(null);
        Assert.True(vm.IsBriefing);
        await vm.StartCommand.ExecuteAsync(null);
        await vm.ContinueCommand.ExecuteAsync(null);
        Assert.True(vm.IsAsking);
        return vm;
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

    private sealed class AdaptiveStub : IAdaptiveEngine
    {
        public Task<QuizRecommendation> RecommendAsync(QuizType quizType, CancellationToken cancellationToken = default) =>
            Task.FromResult(new QuizRecommendation(quizType, 1, 1, false, default));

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

    private sealed class NavigationStub : INavigationService
    {
        public Task GoToAsync(string route) => Task.CompletedTask;

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync() => Task.CompletedTask;
    }

    private sealed class DialogStub : IDialogService
    {
        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) => Task.FromResult(false);

        public Task AlertAsync(string title, string message, string cancel) => Task.CompletedTask;

        public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) => Task.FromResult<string?>(null);

        public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options) => Task.FromResult<string?>(null);
    }

    private sealed class DispatcherStub : IUiDispatcher
    {
        public void Post(Action action)
        {
        }
    }
}
