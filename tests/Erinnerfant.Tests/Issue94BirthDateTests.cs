using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issues #94 (decisions 7 and 8): the exact date of birth gives the age, and setup is only asked for a missing value.</summary>
public sealed class Issue94BirthDateTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 12);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();

    [Theory]
    [InlineData("1948-12-12", 78)]
    [InlineData("1948-12-13", 77)]
    [InlineData("1948-12-11", 78)]
    [InlineData("1948-01-01", 78)]
    [InlineData("1946-12-12", 80)]
    [InlineData("1946-12-13", 79)]
    [InlineData("2021-12-12", 5)]
    public void Age_IsTheNumberOfBirthdaysPassed(string born, int expected) =>
        Assert.Equal(expected, PlayerAge.FromBirthDate(DateTime.Parse(born, System.Globalization.CultureInfo.InvariantCulture), Today));

    [Theory]
    [InlineData(null)]
    [InlineData("2021-12-13")]
    [InlineData("2027-01-01")]
    [InlineData("1905-12-12")]
    public void Age_IsUnknownForAMissingOrImplausibleDate(string? born) =>
        Assert.Null(PlayerAge.FromBirthDate(born is null ? null : DateTime.Parse(born, System.Globalization.CultureInfo.InvariantCulture), Today));

    [Fact]
    public void TheDatePickerRange_MatchesTheAcceptedAges()
    {
        Assert.True(PlayerAge.IsPlausibleBirthDate(PlayerAge.EarliestBirthDate(Today), Today));
        Assert.False(PlayerAge.IsPlausibleBirthDate(PlayerAge.EarliestBirthDate(Today).AddDays(-1), Today));
        Assert.True(PlayerAge.IsPlausibleBirthDate(PlayerAge.LatestBirthDate(Today), Today));
        Assert.False(PlayerAge.IsPlausibleBirthDate(PlayerAge.LatestBirthDate(Today).AddDays(1), Today));
    }

    [Theory]
    [InlineData(1948, 1948)]
    [InlineData(null, 1951)]
    [InlineData(1700, 1951)]
    public void TheSuggestedStart_UsesAnOlderYearOnlyWhenPlausible(int? legacyYear, int expectedYear) =>
        Assert.Equal(new DateOnly(expectedYear, 7, 1), PlayerAge.SuggestedBirthDate(legacyYear, Today));

    [Fact]
    public async Task AnInstallationWithOnlyAYearOfBirth_HasNoAgeUntilTheDateIsEntered()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthYear = 1948 });

        Assert.Null(await new PlayerAgeProvider(_db.People, _time).GetPrimaryUserAgeAsync());
    }

    [Fact]
    public async Task TheDateOfBirth_SurvivesTheDatabase()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthDate = new DateTime(1948, 12, 13) });

        var person = await _db.People.GetPrimaryPersonAsync();

        Assert.Equal(new DateTime(1948, 12, 13), person!.BirthDate);
        Assert.Equal(77, await new PlayerAgeProvider(_db.People, _time).GetPrimaryUserAgeAsync());
    }

    [Fact]
    public async Task AnAbortedGame_StoresTheAge()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthDate = new DateTime(1948, 3, 1) });

        await ScoringEngine(new PlayerAgeProvider(_db.People, _time)).RecordAbortAsync(new QuizAbort(QuizType.DiceQuiz, PlayerKind.MainUser, 2, GameAbortTrigger.EndedByUser, null));

        Assert.Equal(78, Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue)).PlayerAgeYears);
    }

    [Fact]
    public async Task AnAbortedGame_IsStoredWithoutAgeWhenTheAgeCannotBeRead()
    {
        await ScoringEngine(new ThrowingAges()).RecordAbortAsync(new QuizAbort(QuizType.DiceQuiz, PlayerKind.MainUser, 2, GameAbortTrigger.EndedByUser, null));

        Assert.Null(Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue)).PlayerAgeYears);
    }

    [Fact]
    public async Task ADiceQuizRound_StoresTheAge()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthDate = new DateTime(1948, 3, 1) });
        var matching = new MatchingService(new NoOpUnknownMatchAiFallback(), NullLogger<MatchingService>.Instance);
        var engine = new DiceQuizEngine(matching, _db.ProfileAnswers, _db.DiceQuizRounds, new FixedRandomProvider(0.42), _time, NullLogger<DiceQuizEngine>.Instance, new PlayerAgeProvider(_db.People, _time));
        var round = await engine.CreateRoundAsync(1, PlayerKind.MainUser);

        await engine.CompleteRoundAsync(round, PlayerKind.MainUser, new ListMatchResult(MatchOutcome.Matched, 3, 3));

        Assert.Equal(78, Assert.Single(await _db.DiceQuizRounds.GetSinceAsync(DateTime.MinValue)).PlayerAgeYears);
    }

    [Fact]
    public async Task SetupIsNotOffered_WhenNothingIsMissing()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthDate = new DateTime(1948, 3, 1) });

        Assert.False(await Requirement().ShouldOfferSetupAsync());
    }

    [Fact]
    public async Task SetupIsOfferedOnce_ForAnInstallationWithoutDateOfBirth()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthYear = 1948 });
        var requirement = Requirement();

        Assert.True(await requirement.ShouldOfferSetupAsync());
        Assert.False(await requirement.ShouldOfferSetupAsync());
    }

    [Fact]
    public async Task SetupIsOffered_WithoutAPersonOrWithoutAName()
    {
        Assert.True(await Requirement().ShouldOfferSetupAsync());

        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = " ", IsPrimaryUser = true, BirthDate = new DateTime(1948, 3, 1) });
        Assert.True(await Requirement().ShouldOfferSetupAsync());
    }

    [Fact]
    public async Task SetupIsNotOfferedAgain_OnceTheDateOfBirthIsEntered()
    {
        var person = new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthYear = 1948 };
        await _db.People.SavePersonAsync(person);
        var requirement = Requirement();
        Assert.True(await requirement.ShouldOfferSetupAsync());

        person.BirthDate = new DateTime(1948, 3, 1);
        await _db.People.SavePersonAsync(person);

        Assert.False(await Requirement().ShouldOfferSetupAsync());
    }

    [Fact]
    public async Task Setup_NeedsTheDatePickedAndNotJustTheSuggestedStart()
    {
        var navigation = new FakeNavigation();
        var setup = Setup(navigation);
        await setup.NextCommand.ExecuteAsync(null); // Welcome -> Personal
        setup.UserName = "Maria";

        await setup.NextCommand.ExecuteAsync(null);

        Assert.Empty(navigation.Visited);
        Assert.Null(await _db.People.GetPrimaryPersonAsync());
        Assert.False(setup.IsBirthDateChosen);

        setup.BirthDate = new DateTime(1948, 3, 1);
        await setup.NextCommand.ExecuteAsync(null);
        Assert.Equal(SetupViewModel.CapabilitiesStep, setup.CurrentStep);
        Assert.Null(await _db.People.GetPrimaryPersonAsync());

        for (var i = 0; i < 5; i++)
        {
            await setup.NextCommand.ExecuteAsync(null);
        }

        var person = await _db.People.GetPrimaryPersonAsync();
        Assert.Equal(new DateTime(1948, 3, 1), person!.BirthDate);
        Assert.Null(person.BirthYear);
        Assert.Equal(Routes.Main, Assert.Single(navigation.Visited));
    }

    [Fact]
    public async Task Setup_RejectsADateOutsideTheAcceptedAges()
    {
        var navigation = new FakeNavigation();
        var setup = Setup(navigation);
        await setup.NextCommand.ExecuteAsync(null); // Welcome -> Personal
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(2026, 1, 1);

        await setup.NextCommand.ExecuteAsync(null);

        Assert.Empty(navigation.Visited);
        Assert.Null(await _db.People.GetPrimaryPersonAsync());
    }

    [Fact]
    public async Task Setup_StartsOnTheOlderBirthYearButStillAsksForTheDate()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthYear = 1948 });
        var navigation = new FakeNavigation();
        var setup = Setup(navigation);

        await setup.LoadCommand.ExecuteAsync(null);
        await setup.NextCommand.ExecuteAsync(null); // Welcome -> Personal

        Assert.Equal(new DateTime(1948, 7, 1), setup.BirthDate);
        Assert.False(setup.IsBirthDateChosen);
        await setup.NextCommand.ExecuteAsync(null);
        Assert.Empty(navigation.Visited);
    }

    [Fact]
    public async Task Setup_KeepsAKnownDateWhenOpenedAgain()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true, BirthDate = new DateTime(1948, 3, 1) });
        var navigation = new FakeNavigation();
        var setup = Setup(navigation);

        await setup.LoadCommand.ExecuteAsync(null);
        for (var i = 0; i < SetupViewModel.StepCount; i++)
        {
            await setup.NextCommand.ExecuteAsync(null);
        }

        Assert.Equal(new DateTime(1948, 3, 1), setup.BirthDate);
        Assert.Equal(Routes.Main, Assert.Single(navigation.Visited));
    }

    private SetupRequirementService Requirement() => new(_db.People, _time);

    private SetupViewModel Setup(FakeNavigation navigation) => new(
        _db.People,
        new FakeSettingsService(),
        new FakeKioskService(),
        navigation,
        _time,
        NullLogger<SetupViewModel>.Instance);

    private ScoringEngine ScoringEngine(IPlayerAgeProvider ages) => new(
        _db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance, ages);

    private sealed class ThrowingAges : IPlayerAgeProvider
    {
        public Task<int?> GetPrimaryUserAgeAsync() => throw new InvalidOperationException("no age");
    }
}
