using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Tests;

public class TamagotchiMoodCalculatorTests
{
    private static readonly TamagotchiOptions Options = new();
    private static readonly HashSet<TamagotchiCategory> All = [.. Enum.GetValues<TamagotchiCategory>()];

    [Theory]
    [InlineData(2, 2, 2, 20, TamagotchiMood.Overjoyed)]
    [InlineData(2, 1, 1, 15, TamagotchiMood.Happy)]
    [InlineData(2, 1, 1, 10, TamagotchiMood.Sad)]
    [InlineData(1, 1, 0, 0, TamagotchiMood.Sad)]
    [InlineData(1, 0, 0, 0, TamagotchiMood.Angry)]
    [InlineData(0, 0, 0, 0, TamagotchiMood.Angry)]
    public void Mood_FollowsTheFulfillmentOfAllActivities(int calls, int places, int diary, double minutes, TamagotchiMood expected)
    {
        var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(calls, places, diary, minutes), All, Options, allowGrumpyMood: true);

        Assert.Equal(expected, status.Mood);
    }

    [Fact]
    public void TwoFullyFedActivities_MakeTheElephantHappyEvenBelowTheThreshold()
    {
        var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(3, 2, 0, 0), All, Options, allowGrumpyMood: true);

        Assert.Equal(0.5, status.FulfillmentRatio, 3);
        Assert.Equal(2, status.FedCategoryCount);
        Assert.Equal(TamagotchiMood.Happy, status.Mood);
    }

    [Fact]
    public void Fill_IsCappedPerActivity_SoOneBusyActivityCannotHideTheOthers()
    {
        var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(20, 0, 0, 0), All, Options, allowGrumpyMood: true);

        Assert.Equal(0.25, status.FulfillmentRatio, 3);
        Assert.Equal(TamagotchiMood.Sad, status.Mood);
    }

    [Fact]
    public void WithoutTheGrumpyMood_TheLowestMoodIsSad()
    {
        var status = TamagotchiMoodCalculator.Calculate(TamagotchiActivity.None, All, Options, allowGrumpyMood: false);

        Assert.Equal(TamagotchiMood.Sad, status.Mood);
    }

    [Fact]
    public void UnavailableActivities_NeitherFeedNorStarveTheElephant()
    {
        HashSet<TamagotchiCategory> callsOnly = [TamagotchiCategory.Calls];

        var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(2, 0, 0, 0), callsOnly, Options, allowGrumpyMood: true);

        Assert.Equal(1, status.FulfillmentRatio);

        // The only available activity is fully fed, so the elephant is overjoyed (issue #91).
        Assert.Equal(TamagotchiMood.Overjoyed, status.Mood);
        Assert.False(status.For(TamagotchiCategory.Games).IsAvailable);
    }

    [Fact]
    public void WithoutAnyAvailableActivity_TheElephantStaysHappy()
    {
        var status = TamagotchiMoodCalculator.Calculate(TamagotchiActivity.None, new HashSet<TamagotchiCategory>(), Options, allowGrumpyMood: true);

        Assert.Equal(TamagotchiMood.Happy, status.Mood);
    }

    [Fact]
    public void Status_ListsEveryActivityWithItsCount()
    {
        var status = TamagotchiMoodCalculator.Calculate(new TamagotchiActivity(1, 2, 3, 4.5), All, Options, allowGrumpyMood: true);

        Assert.Equal(Enum.GetValues<TamagotchiCategory>(), status.Categories.Select(c => c.Category));
        Assert.Equal((1, 2, 3, 4.5), (status.CallsCount, status.PlacesCount, status.DiaryCount, status.GameMinutes));
        Assert.Equal(TimeSpan.FromHours(48), status.Window);
    }
}
