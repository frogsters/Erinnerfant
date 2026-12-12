using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Covers replaying the searched and the named animal sounds on the result of the "Durchgerüttelt" (issue #40).</summary>
public sealed partial class DiceQuizViewModelTests
{
    private const int SoundLevel = 6;

    private static string ClipOf(DiceQuizItem item) => $"/clips/games/sounds/{item.Key}.ogg";

    /// <summary>Plays the sound level as guest up to the core question.</summary>
    private async Task<DiceQuizViewModel> RecallSoundsAsync(RecordingAudioClipPlayer audio)
    {
        var vm = await StartAsync(SoundLevel, audio: audio, images: new ClipImageStore());
        Assert.Equal(DiceQuizMode.AnimalSounds, vm.Mode);
        await AnswerQuestionsAsync(vm);
        Assert.True(vm.IsRecalling);
        return vm;
    }

    private static async Task SubmitNamesAsync(DiceQuizViewModel vm, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            await ((IAsyncRelayCommand)vm.Options.First(o => o.Text == name).ChooseCommand).ExecuteAsync(null);
        }

        await vm.SubmitAnswerCommand.ExecuteAsync(null);
        Assert.True(vm.IsFinished);
    }

    private async Task<DiceQuizViewModel> FinishSoundRoundAsync(RecordingAudioClipPlayer audio, Func<DiceQuizViewModel, IEnumerable<string>> answer)
    {
        // The settings of the test only apply to the replay on the result, not to the sounds of the remembering step.
        var settings = audio.TakeSettings();
        var vm = await RecallSoundsAsync(audio);
        await SubmitNamesAsync(vm, answer(vm));
        audio.Reset(settings);
        return vm;
    }

    private static IEnumerable<string> SearchedNames(DiceQuizViewModel vm) => vm.Round!.Items.Select(i => i.Name);

    private static IEnumerable<string> OtherNames(DiceQuizViewModel vm) =>
        DiceQuizItemPool.For(DiceQuizMode.AnimalSounds).Where(i => !vm.Round!.Items.Contains(i)).Select(i => i.Name);

    [Fact]
    public async Task Result_WithTheRightAnimals_ListsTheSearchedSoundsOnly()
    {
        var vm = await FinishSoundRoundAsync(new RecordingAudioClipPlayer(), SearchedNames);

        Assert.True(vm.ShowsSampleReview);
        Assert.Equal(vm.Round!.Items.Select(i => i.Name), vm.TargetSamples.Select(s => s.Name));
        Assert.Empty(vm.ChosenSamples);
        Assert.False(vm.ShowsChosenSamples);
        Assert.All(vm.TargetSamples, s => Assert.False(string.IsNullOrEmpty(s.Glyph)));
    }

    [Fact]
    public async Task Result_WithOtherAnimals_AlsoListsTheChosenSounds()
    {
        var vm = await FinishSoundRoundAsync(new RecordingAudioClipPlayer(), v => OtherNames(v).Take(2));

        Assert.True(vm.ShowsChosenSamples);
        Assert.Equal(OtherNames(vm).Take(2).Order(), vm.ChosenSamples.Select(s => s.Name).Order());
        Assert.Equal(vm.Round!.Items.Select(i => i.Name), vm.TargetSamples.Select(s => s.Name));
    }

    [Fact]
    public async Task Result_WithOneRightAndOneWrongAnimal_ListsBothChosenSounds()
    {
        var vm = await FinishSoundRoundAsync(new RecordingAudioClipPlayer(), v => [SearchedNames(v).First(), OtherNames(v).First()]);

        Assert.True(vm.ShowsChosenSamples);
        Assert.Equal(2, vm.ChosenSamples.Count);
        Assert.Contains(vm.Round!.Items[0].Name, vm.ChosenSamples.Select(s => s.Name));
    }

    [Fact]
    public async Task Result_WithAnUnrecognizedAnswer_StillListsTheSearchedSounds()
    {
        var vm = await RecallSoundsAsync(new RecordingAudioClipPlayer());
        vm.AnswerText = "bla bla";

        await vm.SubmitAnswerCommand.ExecuteAsync(null);

        Assert.True(vm.IsFinished);
        Assert.Equal(vm.Round!.Items.Count, vm.TargetSamples.Count);
        Assert.False(vm.ShowsChosenSamples);
    }

    [Fact]
    public async Task Result_OfAnotherMode_HasNoSamples()
    {
        var vm = await StartAsync(1);
        await AnswerQuestionsAsync(vm);
        await ((IAsyncRelayCommand)vm.Options.Single(o => o.Text == vm.Round!.Items[0].Name).ChooseCommand).ExecuteAsync(null);

        Assert.True(vm.IsFinished);
        Assert.False(vm.ShowsSampleReview);
        Assert.Empty(vm.TargetSamples);
    }

    [Fact]
    public async Task Samples_AreHiddenBeforeTheResult()
    {
        var vm = await RecallSoundsAsync(new RecordingAudioClipPlayer());

        Assert.False(vm.ShowsSampleReview);
        Assert.Empty(vm.TargetSamples);
    }

    [Fact]
    public async Task Tap_PlaysExactlyThatSearchedSample()
    {
        var audio = new RecordingAudioClipPlayer();
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var second = vm.TargetSamples[1];

        await second.PlayCommand.ExecuteAsync(null);

        Assert.Equal([ClipOf(second.Item)], audio.Played);
        Assert.False(second.IsPlaying);
        Assert.False(vm.HasNotice);
    }

    [Fact]
    public async Task Tap_PlaysAChosenSampleThatWasNotSearched()
    {
        var audio = new RecordingAudioClipPlayer();
        var vm = await FinishSoundRoundAsync(audio, v => OtherNames(v).Take(1));
        var chosen = Assert.Single(vm.ChosenSamples);

        await chosen.PlayCommand.ExecuteAsync(null);

        Assert.Equal([ClipOf(chosen.Item)], audio.Played);
        Assert.DoesNotContain(vm.Round!.Items, i => i.Key == chosen.Item.Key);
    }

    [Fact]
    public async Task Tap_WhilePlaying_MarksTheSampleAndNamesTheStateForScreenReaders()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];
        var idle = sample.AccessibleName;

        var playing = sample.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);

        Assert.True(sample.IsPlaying);
        Assert.Equal(string.Format(AppResources.DiceQuizSamplePlayingDescriptionFormat, sample.Name), sample.AccessibleName);
        Assert.Equal(string.Format(AppResources.DiceQuizSampleDescriptionFormat, sample.Name), idle);
        Assert.False(vm.TargetSamples[1].IsPlaying);

        audio.Finish();
        await playing;
        Assert.False(sample.IsPlaying);
        Assert.Equal(idle, sample.AccessibleName);
    }

    [Fact]
    public async Task Tap_OnAnotherSample_StopsThePlayingOneFirstSoNothingOverlaps()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, v => [SearchedNames(v).First(), OtherNames(v).First()]);
        var first = vm.TargetSamples[0];
        var second = vm.ChosenSamples.First(s => s.Item.Key != first.Item.Key);

        var playingFirst = first.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);
        var playingSecond = second.PlayCommand.ExecuteAsync(null);
        await playingFirst;
        await audio.WaitForStartsAsync(2);

        Assert.False(first.IsPlaying);
        Assert.True(second.IsPlaying);
        Assert.Equal([ClipOf(first.Item), ClipOf(second.Item)], audio.Played);
        Assert.Equal(1, audio.MaxConcurrent);
        Assert.Equal(1, audio.CancelledCount);

        audio.Finish();
        await playingSecond;
        Assert.False(second.IsPlaying);
    }

    [Fact]
    public async Task Tap_OnThePlayingSample_RestartsItWithoutPilingUp()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];

        var first = sample.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);
        var again = sample.PlayCommand.ExecuteAsync(null);
        await first;
        await audio.WaitForStartsAsync(2);

        Assert.Equal(1, audio.MaxConcurrent);
        Assert.Equal([ClipOf(sample.Item), ClipOf(sample.Item)], audio.Played);
        Assert.True(sample.IsPlaying);

        audio.Finish();
        await again;
        Assert.False(sample.IsPlaying);
    }

    [Fact]
    public async Task RapidTaps_OnlyTheLastOneStartsPlaying()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var (a, b) = (vm.TargetSamples[0], vm.TargetSamples[1]);

        var firstTap = a.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);
        var secondTap = b.PlayCommand.ExecuteAsync(null);
        var thirdTap = a.PlayCommand.ExecuteAsync(null);
        await Task.WhenAll(firstTap, secondTap);
        await audio.WaitForStartsAsync(2);

        Assert.Equal(1, audio.MaxConcurrent);
        Assert.Equal([ClipOf(a.Item), ClipOf(a.Item)], audio.Played);
        Assert.False(b.IsPlaying);

        audio.Finish();
        await thirdTap;
    }

    [Fact]
    public async Task LeavingThePage_StopsThePlayingSample()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];
        var playing = sample.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);

        await vm.PauseAsync();
        await playing;

        Assert.Equal(1, audio.CancelledCount);
        Assert.False(sample.IsPlaying);
        Assert.Equal(0, audio.Active);
    }

    [Fact]
    public async Task PlayingAgain_StopsTheSampleAndClearsTheReview()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];
        var playing = sample.PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);

        await vm.PlayAgainCommand.ExecuteAsync(null);
        await playing;

        Assert.Equal(1, audio.CancelledCount);
        Assert.False(sample.IsPlaying);
        Assert.False(vm.ShowsSampleReview);
        Assert.Empty(vm.TargetSamples);
        Assert.Empty(vm.ChosenSamples);
        Assert.True(vm.IsBriefing);
    }

    [Fact]
    public async Task NextLevel_StopsTheSampleAndClearsTheReview()
    {
        var audio = new RecordingAudioClipPlayer { Blocking = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var playing = vm.TargetSamples[0].PlayCommand.ExecuteAsync(null);
        await audio.WaitForStartsAsync(1);

        await vm.NextLevelCommand.ExecuteAsync(null);
        await playing;

        Assert.Equal(1, audio.CancelledCount);
        Assert.False(vm.ShowsSampleReview);
        Assert.True(vm.IsBriefing);
    }

    [Fact]
    public async Task Tap_WithoutPlayableClip_ShowsACalmNoticeInsteadOfAnError()
    {
        var audio = new RecordingAudioClipPlayer { Succeeds = false };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];

        await sample.PlayCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiceQuizSampleUnavailable, vm.NoticeText);
        Assert.False(vm.HasError);
        Assert.False(sample.IsPlaying);
    }

    [Fact]
    public async Task Tap_WhenThePlayerThrows_IsLoggedAndShowsTheNotice()
    {
        var audio = new RecordingAudioClipPlayer { Throws = true };
        var vm = await FinishSoundRoundAsync(audio, SearchedNames);
        var sample = vm.TargetSamples[0];

        await sample.PlayCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiceQuizSampleUnavailable, vm.NoticeText);
        Assert.False(sample.IsPlaying);

        audio.Throws = false;
        await sample.PlayCommand.ExecuteAsync(null);
        Assert.False(vm.HasNotice);
        Assert.Single(audio.Played);
    }

    private sealed class ClipImageStore : IGameImageStore
    {
        public Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);

        public Task<string?> GetPoolPhotoFileAsync(PoolPhoto photo, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

        public Task<string?> GetArtFileAsync(string assetName, CancellationToken cancellationToken = default) => Task.FromResult<string?>($"/clips/{assetName}");
    }

    /// <summary>An <see cref="IAudioClipPlayer"/> that records clips and, when blocking, plays until finished or cancelled like the real one.</summary>
    private sealed class RecordingAudioClipPlayer : IAudioClipPlayer
    {
        private readonly List<string> _played = [];
        private readonly SemaphoreSlim _started = new(0);
        private TaskCompletionSource _finish = NewGate();
        private int _active;
        private int _maxConcurrent;
        private int _cancelled;

        public bool Blocking { get; set; }

        public bool Succeeds { get; set; } = true;

        public bool Throws { get; set; }

        public IReadOnlyList<string> Played => _played;

        public int Active => Volatile.Read(ref _active);

        public int MaxConcurrent => Volatile.Read(ref _maxConcurrent);

        public int CancelledCount => Volatile.Read(ref _cancelled);

        public async Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default)
        {
            if (Throws)
            {
                throw new InvalidOperationException("No audio");
            }

            var active = Interlocked.Increment(ref _active);
            _maxConcurrent = Math.Max(_maxConcurrent, active);
            _played.Add(file);
            _started.Release();
            try
            {
                if (!Blocking)
                {
                    return Succeeds;
                }

                var gate = _finish.Task;
                var cancelled = NewGate();
                await using (cancellationToken.Register(() => cancelled.TrySetResult()))
                {
                    await Task.WhenAny(gate, cancelled.Task);
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    Interlocked.Increment(ref _cancelled);
                    return false;
                }

                return Succeeds;
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }

        public async Task WaitForStartsAsync(int count)
        {
            // Releases are consumed, so wait for as many as the clips that should have started in total.
            while (Played.Count < count)
            {
                await _started.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }

        public void Finish() => _finish.TrySetResult();

        public (bool Blocking, bool Succeeds, bool Throws) TakeSettings()
        {
            var settings = (Blocking, Succeeds, Throws);
            (Blocking, Succeeds, Throws) = (false, true, false);
            return settings;
        }

        public void Reset((bool Blocking, bool Succeeds, bool Throws) settings)
        {
            (Blocking, Succeeds, Throws) = settings;
            _played.Clear();
            _maxConcurrent = 0;
            _cancelled = 0;
            _finish = NewGate();
        }

        private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
