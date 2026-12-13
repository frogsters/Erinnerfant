using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #91: visitor animals come only with conversations with known contacts, whatever the mood.
/// </summary>
public class Issue91SocialVisitorTests
{
    private static readonly TamagotchiOptions Options = new();
    private static readonly HashSet<TamagotchiCategory> All = [.. Enum.GetValues<TamagotchiCategory>()];
    private static readonly DateTimeOffset Noon = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    private static TamagotchiStatus Calculate(TamagotchiActivity activity, TamagotchiOptions? options = null, HashSet<TamagotchiCategory>? available = null, bool grumpy = true) =>
        TamagotchiMoodCalculator.Calculate(activity, available ?? All, options ?? Options, grumpy);

    // --- Visitors only with conversations ------------------------------------------------------------------------

    [Theory]
    [InlineData(TamagotchiMood.Happy, 0, 0)]
    [InlineData(TamagotchiMood.Sad, 0, 0)]
    [InlineData(TamagotchiMood.Angry, 0, 0)]
    [InlineData(TamagotchiMood.Happy, 1, 1)]
    [InlineData(TamagotchiMood.Sad, 1, 1)]
    [InlineData(TamagotchiMood.Angry, 1, 1)]
    [InlineData(TamagotchiMood.Happy, 2, 2)]
    [InlineData(TamagotchiMood.Sad, 2, 2)]
    [InlineData(TamagotchiMood.Happy, 5, 2)]
    public void Visitors_FollowTheCallsOnly_WhateverTheMood(TamagotchiMood mood, int calls, int expected)
    {
        var status = Calculate(new TamagotchiActivity(calls, 0, 0, 0)) with { Mood = mood };

        Assert.Equal(expected, SocialVisitorPolicy.Resolve(status, TamagotchiScene.Meadow, Noon, isDemoMode: false).Count);
        Assert.Equal(expected, SocialVisitorPolicy.Resolve(status, TamagotchiScene.Desert, Noon, isDemoMode: false).Count);
    }

    [Fact]
    public async Task Visitors_UseTheCallsThatMeetTheMinimumDuration()
    {
        var pool = new FakeDataPoolService();
        AddCall(pool, 20);
        AddCall(pool, 30);
        var service = new TamagotchiService(pool, new EmptyScores(), new FakeFeatureFlagService(), new FakeSettingsService(), new FixedTimeProvider(Noon), Options, NullLogger<TamagotchiService>.Instance);

        var shortOnly = await service.GetStatusAsync();
        Assert.Empty(SocialVisitorPolicy.Resolve(shortOnly, TamagotchiScene.Meadow, Noon, isDemoMode: false));

        AddCall(pool, 90);
        var one = await service.GetStatusAsync();
        Assert.Single(SocialVisitorPolicy.Resolve(one, TamagotchiScene.Meadow, Noon, isDemoMode: false));
    }

    [Fact]
    public void DemoMode_StillCyclesTheVisitorsWithoutCalls()
    {
        var status = Calculate(TamagotchiActivity.None);
        var counts = Enumerable.Range(0, 4)
            .Select(i => SocialVisitorPolicy.Resolve(status, TamagotchiScene.Meadow, Noon + (DemoModeTimings.VisitorCycle * i), isDemoMode: true).Count)
            .ToList();

        Assert.Equal([0, 1, 2, 1], counts);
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
}
