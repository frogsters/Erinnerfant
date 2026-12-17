using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #94 (decision 6): a guest picks a predefined age range, may skip it, and is never stored.</summary>
public sealed class Issue94GuestAgeGroupTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public void TheAgeRanges_AreUnder60AndTheDecadesUpTo90Plus() =>
        Assert.Equal(["0–59", "60–69", "70–79", "80–89", "90+"], AgeGroups.All.Select(g => g.Label));

    [Theory]
    [InlineData(5, "0–59")]
    [InlineData(59, "0–59")]
    [InlineData(60, "60–69")]
    [InlineData(79, "70–79")]
    [InlineData(89, "80–89")]
    [InlineData(90, "90+")]
    [InlineData(112, "90+")]
    public void EveryAge_BelongsToExactlyOneRange(int age, string label)
    {
        Assert.Equal(label, AgeGroups.For(age).Label);
        Assert.Single(AgeGroups.All, g => g.Contains(age));
    }

    [Fact]
    public void TheTitles_ReadAsGermanRanges() =>
        Assert.Equal(
            ["Unter 60 Jahre", "60 bis 69 Jahre", "70 bis 79 Jahre", "80 bis 89 Jahre", "90 Jahre und älter"],
            AgeGroups.All.Select(AgeGroupPresentation.GetTitle));

    [Fact]
    public async Task AGuest_ChoosesARangeInsteadOfTypingAnAge()
    {
        ActivePlayer? chosen = null;
        var picker = NewPicker(p => chosen = p);
        await picker.ShowAsync(canCancel: false);

        picker.ChooseGuestCommand.Execute(null);
        Assert.True(picker.IsAskingGuestAge);
        Assert.Null(chosen);
        Assert.Equal(["Kinder und Jugendliche", "Erwachsene unter 60", "60 bis 79 Jahre", "80 Jahre und älter"], picker.GuestAgeGroups.Select(o => o.Title));

        await picker.GuestAgeGroups[2].ChooseCommand.ExecuteAsync(null);

        Assert.Equal(PlayerKind.Guest, chosen!.Kind);
        Assert.Equal(GuestAgeRanges.All[2], chosen.AgeGroup);
        Assert.False(picker.IsAskingGuestAge);
    }

    [Fact]
    public async Task AGuest_MaySkipTheRange()
    {
        ActivePlayer? chosen = null;
        var picker = NewPicker(p => chosen = p);
        await picker.ShowAsync(canCancel: false);
        picker.ChooseGuestCommand.Execute(null);

        await picker.SkipGuestAgeCommand.ExecuteAsync(null);

        Assert.Equal(PlayerKind.Guest, chosen!.Kind);
        Assert.Null(chosen.AgeGroup);
    }

    [Fact]
    public async Task ARangeIsIgnored_WhenNoGuestIsBeingAsked()
    {
        ActivePlayer? chosen = null;
        var picker = NewPicker(p => chosen = p);
        await picker.ShowAsync(canCancel: false);

        await picker.GuestAgeGroups[0].ChooseCommand.ExecuteAsync(null);

        Assert.Null(chosen);
    }

    [Fact]
    public async Task AGuestRound_IsStillNotStored_WhateverTheRange()
    {
        var engine = new ScoringEngine(
            _db.Scores,
            _db.HighScores,
            new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), new ManualTimeProvider(DateTimeOffset.UnixEpoch)),
            new ManualTimeProvider(DateTimeOffset.UnixEpoch),
            NullLogger<ScoringEngine>.Instance);

        var outcome = await engine.RecordRoundAsync(new QuizRoundResult(QuizType.DiceQuiz, PlayerKind.Guest, 1, new QuizRoundScore(80, 0.8), TimeSpan.FromSeconds(30), 1, true));

        Assert.False(outcome.IsRecorded);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
    }

    [Fact]
    public void TheNormBands_AreDefinedForEveryAgeRange()
    {
        Assert.Equal(AgeGroups.All, AgeNormCatalog.Bands.Select(b => b.Group));
        Assert.Equal("70–79", AgeNormCatalog.Find(70).Group.Label);
        Assert.Equal("90+", AgeNormCatalog.Find(101).Group.Label);
    }

    private PlayerPickerViewModel NewPicker(Action<ActivePlayer> chosen) =>
        new(new PlayerService(_db.People, NullLogger<PlayerService>.Instance), p => { chosen(p); return Task.CompletedTask; });
}

/// <summary>Issue #115: guests, including grandchildren, pick one of four broader ranges shown as picture buttons; the comparison keeps its decades.</summary>
public sealed class Issue115GuestAgePictureButtonTests
{
    [Fact]
    public void TheGuestRanges_AreTheFourBroaderRanges()
    {
        Assert.Equal(["0–17", "18–59", "60–79", "80+"], GuestAgeRanges.All.Select(g => g.Label));
    }

    [Fact]
    public void EveryGuestRange_HasItsOwnComicPortrait()
    {
        var options = GuestAgeRanges.All.Select(g => new GuestAgeGroupOption(g, _ => Task.CompletedTask)).ToList();

        Assert.Equal(
            ["guest_age_children.png", "guest_age_adults.png", "guest_age_60_79.png", "guest_age_80_plus.png"],
            options.Select(o => o.Image));
        Assert.All(options, o => Assert.True(File.Exists(Path.Combine(RepositoryRoot(), "Resources", "Raw", "age", o.Image)), o.Image));
    }

    [Fact]
    public void TheComparison_KeepsTheDecadeGroups()
    {
        Assert.Equal(["0–59", "60–69", "70–79", "80–89", "90+"], AgeGroups.All.Select(g => g.Label));
        Assert.Equal(AgeGroups.All, AgeNormCatalog.Bands.Select(b => b.Group));
    }

    [Fact]
    public void TheGuestAgeStep_ShowsFourPictureButtonsInATwoByTwoGrid()
    {
        var ns = (System.Xml.Linq.XNamespace)"http://schemas.microsoft.com/dotnet/2021/maui";
        var root = System.Xml.Linq.XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "PlayerPickerView.xaml")).Root!;
        var grid = root.Descendants(ns + "Grid").Single(g => g.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "GuestAgeGroupList"));

        Assert.Equal("Auto,Auto", (string?)grid.Attribute("RowDefinitions"));
        var buttons = grid.Elements(ns + "Border").ToList();
        Assert.Equal(4, buttons.Count);
        Assert.All(buttons, b => Assert.Single(b.Descendants(ns + "Image")));
        Assert.Contains(root.Descendants(ns + "Button"), b => ((string?)b.Attribute("Command")) == "{Binding SkipGuestAgeCommand}");
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.sln")))
        {
            dir = dir.Parent;
        }

        return dir!.FullName;
    }
}
