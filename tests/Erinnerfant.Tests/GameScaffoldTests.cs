using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Guards the shared game frame of issue #136: the exit placement rule, the pause and help overlays and the markup.</summary>
public class GameScaffoldTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Theory]
    [InlineData(CapabilityLevel.Independent, false)]
    [InlineData(CapabilityLevel.SomeSupport, true)]
    [InlineData(CapabilityLevel.StrongSupport, true)]
    public void ExitPlacement_ShowsFooterExitActionsUnlessPhoneExperienceIsMostExperienced(CapabilityLevel phoneExperience, bool expected)
    {
        var store = new ProfileStore(new CapabilityProfile(PhoneExperience: phoneExperience));

        Assert.Equal(expected, GameExitPlacementPolicy.ShowsExitActionsInFooterFor(phoneExperience));
        Assert.Equal(expected, new GameExitPlacementPolicy(store).ShowsExitActionsInFooter);
    }

    [Fact]
    public void ExitPlacement_FollowsTheSavedAssessmentWhenItChanges()
    {
        var store = new ProfileStore(new CapabilityProfile(PhoneExperience: CapabilityLevel.Independent));
        var policy = new GameExitPlacementPolicy(store);
        Assert.False(policy.ShowsExitActionsInFooter);

        store.Save(new CapabilityProfile(PhoneExperience: CapabilityLevel.StrongSupport));

        Assert.True(policy.ShowsExitActionsInFooter);
    }

    [Fact]
    public void ExitPlacement_IgnoresTheOtherAssessmentAreas()
    {
        var store = new ProfileStore(new CapabilityProfile(
            Vision: CapabilityLevel.StrongSupport,
            Hearing: CapabilityLevel.StrongSupport,
            Dexterity: CapabilityLevel.StrongSupport,
            Memory: CapabilityLevel.StrongSupport,
            PhoneExperience: CapabilityLevel.Independent));

        Assert.False(new GameExitPlacementPolicy(store).ShowsExitActionsInFooter);
    }

    [Fact]
    public async Task Back_OpensThePauseOverlayWhileARoundRunsAndPausesTheGame()
    {
        var game = new FakeGame { IsPlaying = true };
        var scaffold = Create(game);

        await scaffold.HandleBackAsync();

        Assert.True(scaffold.IsPauseVisible);
        Assert.Equal(1, game.PauseCount);
        Assert.Equal(0, game.LeaveCount);
    }

    [Fact]
    public async Task Back_ClosesThePauseOverlayAndContinuesTheRound()
    {
        var game = new FakeGame { IsPlaying = true };
        var scaffold = Create(game);
        await scaffold.HandleBackAsync();

        await scaffold.HandleBackAsync();

        Assert.Equal(GameScaffoldOverlay.None, scaffold.Overlay);
        Assert.Equal(1, game.ResumeCount);
        Assert.Equal(0, game.LeaveCount);
    }

    [Fact]
    public async Task Back_LeavesWithoutPauseWhenNoRoundRuns()
    {
        var game = new FakeGame { IsPlaying = false };
        var scaffold = Create(game);

        await scaffold.HandleBackAsync();

        Assert.Equal(GameScaffoldOverlay.None, scaffold.Overlay);
        Assert.Equal(1, game.LeaveCount);
    }

    [Fact]
    public async Task Help_PausesTheRoundAndClosingContinuesIt()
    {
        var game = new FakeGame { IsPlaying = true, HelpText = "Finde Hugo." };
        var scaffold = Create(game);

        scaffold.OpenHelpCommand.Execute(null);
        Assert.True(scaffold.IsHelpVisible);
        Assert.Equal("Finde Hugo.", scaffold.HelpText);
        Assert.Equal(1, game.PauseCount);

        await scaffold.HandleBackAsync();
        Assert.Equal(GameScaffoldOverlay.None, scaffold.Overlay);
        Assert.Equal(1, game.ResumeCount);
    }

    [Fact]
    public async Task Pause_OffersContinueLaterOnlyForGamesThatSaveOpenGames()
    {
        var saving = Create(new FakeGame { IsPlaying = true }, continueLater: () => Task.CompletedTask);
        var shortRound = Create(new FakeGame { IsPlaying = true });

        Assert.True(saving.CanContinueLater);
        Assert.False(shortRound.CanContinueLater);
        await Task.CompletedTask;
    }

    [Theory]
    [InlineData(CapabilityLevel.Independent, false)]
    [InlineData(CapabilityLevel.SomeSupport, true)]
    [InlineData(CapabilityLevel.StrongSupport, true)]
    public void Footer_ShowsExitActionsOnlyWhilePlayingAndDependingOnPhoneExperience(CapabilityLevel phoneExperience, bool expected)
    {
        var game = new FakeGame { IsPlaying = true };
        var scaffold = Create(game, new GameExitPlacementPolicy(new ProfileStore(new CapabilityProfile(PhoneExperience: phoneExperience))), () => Task.CompletedTask);

        Assert.Equal(expected, scaffold.ShowsExitActionsInFooter);
        Assert.Equal(expected, scaffold.ShowsContinueLaterInFooter);

        game.IsPlaying = false;
        scaffold.RefreshFromGame();

        Assert.False(scaffold.ShowsExitActionsInFooter);
    }

    [Fact]
    public void Footer_NeverShowsContinueLaterForShortRounds()
    {
        var scaffold = Create(
            new FakeGame { IsPlaying = true },
            new GameExitPlacementPolicy(new ProfileStore(new CapabilityProfile(PhoneExperience: CapabilityLevel.StrongSupport))));

        Assert.True(scaffold.ShowsExitActionsInFooter);
        Assert.False(scaffold.ShowsContinueLaterInFooter);
    }

    [Fact]
    public async Task PauseActions_RunContinueLaterEndAndSwitchPlayerAndCloseTheOverlay()
    {
        var game = new FakeGame { IsPlaying = true };
        var later = 0;
        var scaffold = Create(game, continueLater: () =>
        {
            later++;
            return Task.CompletedTask;
        });

        await scaffold.HandleBackAsync();
        await scaffold.ContinueLaterCommand.ExecuteAsync(null);
        Assert.Equal(1, later);
        Assert.Equal(GameScaffoldOverlay.None, scaffold.Overlay);

        await scaffold.HandleBackAsync();
        await scaffold.EndGameCommand.ExecuteAsync(null);
        Assert.Equal(1, game.EndCount);

        await scaffold.HandleBackAsync();
        await scaffold.SwitchPlayerCommand.ExecuteAsync(null);
        Assert.Equal(1, game.SwitchCount);
        Assert.Equal(GameScaffoldOverlay.None, scaffold.Overlay);
    }

    [Fact]
    public void StatusPill_JoinsOnlyThePartsThatHaveText()
    {
        Assert.Equal("Stufe 2 · Frage 1 von 4", GameScaffoldHost.JoinStatus(["Stufe 2", "", null, " Frage 1 von 4 "]));
        Assert.Equal(string.Empty, GameScaffoldHost.JoinStatus([null, " "]));
    }

    [Theory]
    [InlineData("TextScale.Large => 72d")]
    [InlineData("TextScale.ExtraLarge => 80d")]
    [InlineData("_ => 64d")]
    public void Header_HasAFixedHeightPerTextSize(string rule)
    {
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Controls", "GameScaffoldView.xaml.cs"));

        Assert.Contains(rule, source, StringComparison.Ordinal);
    }

    [Fact]
    public void ScaffoldMarkup_OffersPauseActionsAndFollowsTheButtonPresentation()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "GameScaffoldView.xaml")).Root!;
        var commands = root.Descendants().Select(e => (string?)e.Attribute("Command")).Where(c => c is not null).ToList();
        var exitActions = Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Name") == "ExitActions");

        Assert.Contains("{Binding BackCommand}", commands);
        Assert.Contains("{Binding OpenHelpCommand}", commands);
        Assert.Contains("{Binding ResumeCommand}", commands);
        Assert.Contains("{Binding SwitchPlayerCommand}", commands);
        Assert.Contains("{Binding ContinueLaterCommand}", commands);
        Assert.Contains("{Binding EndGameCommand}", commands);
        Assert.Equal("{Binding ShowsExitActionsInFooter}", (string?)exitActions.Attribute("IsVisible"));
        Assert.All(exitActions.Elements(), e => Assert.Equal("{Binding ButtonPresentation}", (string?)e.Attribute("Presentation")));
        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName is "FlexLayout" or "GameHeaderView");
        Assert.DoesNotContain(root.Descendants(), e => (string?)e.Attribute("BindingContext") is not null && e.Attribute("IsVisible") is not null);
    }

    [Theory]
    [InlineData("ImagePuzzlePage")]
    [InlineData("FindHugoPage")]
    [InlineData("DiceQuizPage")]
    [InlineData("StroopPage")]
    [InlineData("SimonSaysPage")]
    [InlineData("ReactionTestPage")]
    [InlineData("DrawingPage")]
    [InlineData("RecallQuizPage")]
    public void GamePage_UsesTheSharedGameFrameAndKeepsWhoIsPlayingOnTop(string page)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", $"{page}.xaml")).Root!;
        var content = root.Elements().First(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal));
        var layers = content.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();

        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("{Binding Scaffold}", (string?)layers[0].Attribute("Scaffold"));
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName is "FlexLayout" or "GameHeaderView");
    }

    private static GameScaffoldViewModel Create(FakeGame game, IGameExitPlacementPolicy? policy = null, Func<Task>? continueLater = null) =>
        new(game, "Spiel", () =>
        {
            game.LeaveCount++;
            return Task.CompletedTask;
        }, () =>
        {
            game.EndCount++;
            return Task.CompletedTask;
        }, () => { }, policy ?? new GameExitPlacementPolicy(new ProfileStore(new CapabilityProfile())), new FakeSettingsService(), continueLater);

    private sealed class ProfileStore(CapabilityProfile profile) : ICapabilityProfileStore
    {
        public CapabilityProfile Current { get; private set; } = profile;

        public bool HasSavedProfile => true;

        public void Save(CapabilityProfile profile) => Current = profile;
    }

    private sealed class FakeGame : IGameScaffoldClient
    {
        public bool IsBriefing { get; set; }

        public bool IsPlaying { get; set; }

        public bool IsFinished { get; set; }

        public bool IsPlayerPickerVisible { get; set; }

        public bool IsReading { get; set; }

        public string HelpText { get; set; } = string.Empty;

        public bool CanCancelPlayerPicker { get; set; }

        public int PauseCount { get; private set; }

        public int ResumeCount { get; private set; }

        public int LeaveCount { get; set; }

        public int EndCount { get; set; }

        public int SwitchCount { get; private set; }

        public void PauseForOverlay() => PauseCount++;

        public void ResumeAfterOverlay() => ResumeCount++;

        public Task SwitchPlayerAsync()
        {
            SwitchCount++;
            return Task.CompletedTask;
        }

        public Task CancelPlayerPickerAsync() => Task.CompletedTask;
    }
}
