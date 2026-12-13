using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #85: the year of birth gives the age that is stored with every game measurement.</summary>
public sealed class Issue85PlayerAgeTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();

    [Theory]
    [InlineData(1948, 78)]
    [InlineData(null, null)]
    [InlineData(1890, null)]
    [InlineData(2025, null)]
    public void Age_IsTheAgeReachedThisYear(int? birthYear, int? expected) =>
        Assert.Equal(expected, PlayerAge.FromBirthYear(birthYear, new DateOnly(2026, 12, 12)));

    [Fact]
    public async Task ARecordedRound_CarriesTheAgeOfThePrimaryUser()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthYear = 1948 });

        await Engine(new PlayerAgeProvider(_db.People, _time)).RecordRoundAsync(Round());

        Assert.Equal(78, Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue)).PlayerAgeYears);
    }

    [Fact]
    public async Task WithoutAYearOfBirth_TheAgeStaysUnknown()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true });

        await Engine(new PlayerAgeProvider(_db.People, _time)).RecordRoundAsync(Round());

        Assert.Null(Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue)).PlayerAgeYears);
    }

    [Fact]
    public async Task AGuest_IsAskedForTheAgeBeforePlaying()
    {
        ActivePlayer? chosen = null;
        var picker = new PlayerPickerViewModel(new PlayerService(_db.People, NullLogger<PlayerService>.Instance), p => { chosen = p; return Task.CompletedTask; });
        await picker.ShowAsync(canCancel: false);

        picker.ChooseGuestCommand.Execute(null);
        Assert.True(picker.IsAskingGuestAge);
        Assert.Null(chosen);

        picker.GuestAge = "200";
        await picker.ConfirmGuestAgeCommand.ExecuteAsync(null);
        Assert.True(picker.HasGuestAgeError);

        picker.GuestAge = "72";
        await picker.ConfirmGuestAgeCommand.ExecuteAsync(null);
        Assert.Equal(72, chosen!.AgeYears);
        Assert.Equal(PlayerKind.Guest, chosen.Kind);
    }

    [Theory]
    [InlineData(45, "0–59")]
    [InlineData(70, "70–79")]
    [InlineData(89, "80–89")]
    [InlineData(101, "90+")]
    public void AgeNormCatalog_FindsTheGroup(int age, string label) => Assert.Equal(label, AgeNormCatalog.Find(age).Label);

    [Fact]
    public void AgeComparison_GroupsCountedRoundsAndKeepsUnknownAgesApart()
    {
        ScoreEntry Round(int? age, double score, bool completed = true) => new() { Id = Guid.NewGuid(), PlayerAgeYears = age, ScoreValue = score, IsCompleted = completed };

        var report = AgeComparisonReport.Summarize([Round(78, 50), Round(78, 70), Round(82, 90), Round(null, 40), Round(78, 10, completed: false)]);

        var seventies = report.Groups.Single(g => g.Band.MinAge == 70);
        Assert.Equal(2, seventies.Rounds);
        Assert.Equal(60, seventies.AverageScore);
        Assert.Equal(0, seventies.Position);
        Assert.Equal(1, report.Groups.Single(g => g.Band.MinAge == 80).Position);
        Assert.Null(report.Groups.Single(g => g.Band.MinAge == 60).Position);
        Assert.Equal(1, report.UnknownRounds);
    }

    private ScoringEngine Engine(IPlayerAgeProvider ages) => new(
        _db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance, ages);

    private static QuizRoundResult Round() =>
        new(QuizType.DiceQuiz, PlayerKind.MainUser, 1, new QuizRoundScore(80, 0.8), TimeSpan.FromSeconds(30), 1, true);
}
