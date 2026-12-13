using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #91: the elephant is only happy with enough conversations with known contacts, and visitor animals come only
/// with such conversations, whatever the mood.
/// </summary>
public class Issue91SocialMoodTests
{
    private static readonly TamagotchiOptions Options = new();
    private static readonly HashSet<TamagotchiCategory> All = [.. Enum.GetValues<TamagotchiCategory>()];
    private static readonly DateTimeOffset Noon = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    private static TamagotchiStatus Calculate(TamagotchiActivity activity, TamagotchiOptions? options = null, HashSet<TamagotchiCategory>? available = null, bool grumpy = true) =>
        TamagotchiMoodCalculator.Calculate(activity, available ?? All, options ?? Options, grumpy);

    // --- Happy needs conversations -------------------------------------------------------------------------------

    [Fact]
    public void HappyCallsFill_IsHalfByDefault() => Assert.Equal(0.5, Options.HappyCallsFill);

    [Fact]
    public void WellFedWithoutCalls_IsNotHappy()
    {
        // Places, diary and games full: 75 %, but no conversation.
        var status = Calculate(new TamagotchiActivity(0, 2, 2, 20));

        Assert.Equal(0.75, status.FulfillmentRatio, 3);
        Assert.Equal(TamagotchiMood.Sad, status.Mood);
    }

    [Fact]
    public void TwoFullActivitiesWithoutCalls_AreNotHappy()
    {
        var status = Calculate(new TamagotchiActivity(0, 2, 2, 0));

        Assert.Equal(2, status.FedCategoryCount);
        Assert.Equal(TamagotchiMood.Sad, status.Mood);
    }

    [Fact]
    public void WellFedWithOneCall_IsHappy()
    {
        var status = Calculate(new TamagotchiActivity(1, 2, 2, 20));

        Assert.Equal(TamagotchiMood.Happy, status.Mood);
    }

    [Fact]
    public void TwoFullActivitiesWithOneCall_AreHappy()
    {
        Assert.Equal(TamagotchiMood.Happy, Calculate(new TamagotchiActivity(1, 2, 2, 0)).Mood);
    }

    [Fact]
    public void WithoutCallsAndLittleActivity_TheLowerMoodsStay()
    {
        Assert.Equal(TamagotchiMood.Angry, Calculate(new TamagotchiActivity(0, 0, 0, 0)).Mood);
        Assert.Equal(TamagotchiMood.Sad, Calculate(new TamagotchiActivity(0, 0, 0, 0), grumpy: false).Mood);
    }

    [Fact]
    public void TheCallsGate_FollowsItsOption()
    {
        var strict = Options with { HappyCallsFill = 1 };
        var busy = new TamagotchiActivity(1, 2, 2, 20);

        Assert.Equal(TamagotchiMood.Happy, Calculate(busy).Mood);
        Assert.Equal(TamagotchiMood.Sad, Calculate(busy, strict).Mood);
        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(busy with { CallsCount = 2 }, strict).Mood);
    }

    [Fact]
    public void WithTheCallsFeatureDisabled_TheGateIsSkipped()
    {
        HashSet<TamagotchiCategory> withoutCalls = [TamagotchiCategory.Places, TamagotchiCategory.Diary, TamagotchiCategory.Games];

        var status = Calculate(new TamagotchiActivity(0, 2, 2, 20), available: withoutCalls);

        // All three available activities are fully fed and the calls gate is skipped: overjoyed.
        Assert.Equal(TamagotchiMood.Overjoyed, status.Mood);
    }

    [Fact]
    public void DemoMode_OneCallOpensTheGate()
    {
        var demo = TamagotchiOptions.DemoMode;

        Assert.Equal(1, demo.CallsTarget);
        Assert.Equal(TamagotchiMood.Sad, Calculate(new TamagotchiActivity(0, 1, 1, 1), demo).Mood);
        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(new TamagotchiActivity(1, 1, 1, 1), demo).Mood);
    }

    [Fact]
    public async Task Service_CountsOnlyKnownContactsOfTheMinimumDuration_ForTheGate()
    {
        var pool = new FakeDataPoolService();
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings(MinimumCallSeconds: 120));
        var features = FeaturesWithoutPlacesAndGames();
        AddCall(pool, 300, knownContact: false);
        AddCall(pool, 90);
        AddDiary(pool);
        AddDiary(pool);
        var service = new TamagotchiService(pool, new EmptyScores(), features, settings, new FixedTimeProvider(Noon), Options, NullLogger<TamagotchiService>.Instance);

        var without = await service.GetStatusAsync();
        Assert.Equal(0, without.CallsCount);
        Assert.NotEqual(TamagotchiMood.Happy, without.Mood);

        AddCall(pool, 150);
        var with = await service.GetStatusAsync();
        Assert.Equal(1, with.CallsCount);
        Assert.Equal(TamagotchiMood.Happy, with.Mood);
    }

    [Fact]
    public async Task Service_InDemoMode_AppliesTheGateWithTheDemoTarget()
    {
        var pool = new FakeDataPoolService();
        AddDiary(pool);
        AddDiary(pool);
        var demo = new FakeDemoModeService { IsEnabled = true };
        var features = FeaturesWithoutPlacesAndGames();
        var service = new TamagotchiService(pool, new EmptyScores(), features, new FakeSettingsService(), new FixedTimeProvider(Noon), Options, NullLogger<TamagotchiService>.Instance, demo);

        Assert.Equal(TamagotchiMood.Sad, (await service.GetStatusAsync()).Mood);
        AddCall(pool, 90);
        Assert.Equal(TamagotchiMood.Overjoyed, (await service.GetStatusAsync()).Mood);
    }

    private static void AddCall(FakeDataPoolService pool, int seconds, bool knownContact = true) =>
        pool.Add(new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Call,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = Noon.UtcDateTime.AddMinutes(-2),
            LocalTime = Noon.UtcDateTime.AddMinutes(-2),
            Title = "Anruf",
            Duration = TimeSpan.FromSeconds(seconds),
            CallDirection = CallDirection.Incoming,
            RelatedContactId = knownContact ? Guid.NewGuid() : null
        });

    private static void AddDiary(FakeDataPoolService pool) =>
        pool.Add(new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Event,
            EventSource = EventSource.Voice,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = Noon.UtcDateTime.AddMinutes(-1),
            LocalTime = Noon.UtcDateTime.AddMinutes(-1),
            Title = "Ort"
        });

    /// <summary>Only calls and the diary count, so the diary alone can lift the ratio above the happy threshold.</summary>
    private static FakeFeatureFlagService FeaturesWithoutPlacesAndGames()
    {
        var features = new FakeFeatureFlagService();
        features.Disabled.Add(FeatureNames.Places);
        features.Disabled.Add(FeatureNames.Games);
        return features;
    }

    private sealed class EmptyScores : Erinnerfant.Data.IScoreRepository
    {
        public Task AddScoreAsync(Erinnerfant.Models.Quiz.ScoreEntry entry) => throw new NotSupportedException();

        public Task AddAbortAsync(Erinnerfant.Models.Quiz.GameAbortEntry entry) => throw new NotSupportedException();

        public Task<IReadOnlyList<Erinnerfant.Models.Quiz.ScoreEntry>> GetScoresAsync(DateTime fromUtc, Erinnerfant.Models.Quiz.QuizType? quizType = null, bool includeExcluded = false) =>
            Task.FromResult<IReadOnlyList<Erinnerfant.Models.Quiz.ScoreEntry>>([]);

        public Task<IReadOnlyList<Erinnerfant.Models.Quiz.ScoreEntry>> GetLatestScoresAsync(Erinnerfant.Models.Quiz.QuizType quizType, int count) => throw new NotSupportedException();

        public Task<IReadOnlyList<Erinnerfant.Models.Quiz.GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, Erinnerfant.Models.Quiz.QuizType? quizType = null, bool includeExcluded = false) => throw new NotSupportedException();

        public Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded) => throw new NotSupportedException();
    }
    // --- Overjoyed ------------------------------------------------------------------------------------------------

    [Fact]
    public void OverjoyedOptions_AreEightyPercentAndThreeCategories()
    {
        Assert.Equal(0.8, Options.OverjoyedThreshold);
        Assert.Equal(3, Options.OverjoyedFedCategories);
    }

    [Fact]
    public void EightyPercentWithFullCalls_IsOverjoyed()
    {
        // 2 calls, 2 places, 1 diary, 12 min: (1 + 1 + 0.5 + 0.6) / 4 = 0.775 -> happy; raise diary to reach 0.8.
        var happy = Calculate(new TamagotchiActivity(2, 2, 1, 12));
        Assert.Equal(TamagotchiMood.Happy, happy.Mood);

        var overjoyed = Calculate(new TamagotchiActivity(2, 2, 2, 9));
        Assert.True(overjoyed.FulfillmentRatio >= 0.8);
        Assert.Equal(TamagotchiMood.Overjoyed, overjoyed.Mood);
    }

    [Fact]
    public void EightyPercentWithoutFullCalls_IsOnlyHappy()
    {
        // Calls 1 of 2 = 50 %: gate for happy open, but calls not fully fed.
        var status = Calculate(new TamagotchiActivity(1, 2, 2, 20));

        Assert.True(status.FulfillmentRatio >= 0.8);
        Assert.Equal(TamagotchiMood.Happy, status.Mood);
    }

    [Fact]
    public void ThreeFullCategoriesIncludingCalls_AreOverjoyedBelowEightyPercent()
    {
        var status = Calculate(new TamagotchiActivity(2, 2, 2, 0));

        Assert.Equal(0.75, status.FulfillmentRatio, 3);
        Assert.Equal(TamagotchiMood.Overjoyed, status.Mood);
    }

    [Fact]
    public void ThreeFullCategoriesWithoutCalls_AreNotOverjoyed()
    {
        var status = Calculate(new TamagotchiActivity(0, 2, 2, 20));

        Assert.NotEqual(TamagotchiMood.Overjoyed, status.Mood);
    }

    [Fact]
    public void WithTwoEnabledCategories_BothMustBeFull()
    {
        HashSet<TamagotchiCategory> callsAndPlaces = [TamagotchiCategory.Calls, TamagotchiCategory.Places];

        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(new TamagotchiActivity(2, 2, 0, 0), available: callsAndPlaces).Mood);
        Assert.Equal(TamagotchiMood.Happy, Calculate(new TamagotchiActivity(2, 1, 0, 0), available: callsAndPlaces).Mood);
    }

    [Fact]
    public void WithTheCallsFeatureDisabled_OverjoyedNeedsNoCalls()
    {
        HashSet<TamagotchiCategory> withoutCalls = [TamagotchiCategory.Places, TamagotchiCategory.Diary, TamagotchiCategory.Games];

        Assert.Equal(TamagotchiMood.Overjoyed, Calculate(new TamagotchiActivity(0, 2, 2, 10), available: withoutCalls).Mood);
    }

    [Fact]
    public void WithoutAnyAvailableActivity_TheElephantStaysHappyNotOverjoyed()
    {
        Assert.Equal(TamagotchiMood.Happy, Calculate(TamagotchiActivity.None, available: []).Mood);
    }

    [Fact]
    public void Overjoyed_IsCheerfulAndStandsOnTheMeadow()
    {
        Assert.True(TamagotchiMood.Overjoyed.IsCheerful());
        Assert.Equal(TamagotchiScene.Meadow, TamagotchiLandscape.For(TamagotchiMood.Overjoyed));
        Assert.Equal("Überglücklich", DashboardTamagotchiPresentation.GetMoodTitle(TamagotchiMood.Overjoyed));
    }

}
