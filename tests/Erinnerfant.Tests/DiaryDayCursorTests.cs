using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

public sealed class DiaryDayCursorTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
    private readonly DiaryDayCursor _cursor;

    public DiaryDayCursorTests()
    {
        _cursor = new DiaryDayCursor(_time);
    }

    [Fact]
    public void NewCursor_ShowsTodayAndFollowsIt()
    {
        Assert.Equal(Today, _cursor.Day);
        Assert.True(_cursor.IsToday);
        Assert.True(_cursor.FollowsToday);
    }

    [Fact]
    public void Previous_StopsFollowingToday()
    {
        Assert.Equal(Today.AddDays(-1), _cursor.Previous());
        Assert.False(_cursor.IsToday);
        Assert.False(_cursor.FollowsToday);
    }

    [Fact]
    public void NextAndSelect_NeverGoBeyondToday()
    {
        Assert.Equal(Today, _cursor.Next());
        Assert.Equal(Today, _cursor.Select(Today.AddDays(5)));
        Assert.True(_cursor.FollowsToday);
    }

    [Fact]
    public void Refresh_MovesToTheNewDayAfterMidnightOnlyWhileFollowingToday()
    {
        _time.Advance(TimeSpan.FromHours(10));

        Assert.Equal(Today.AddDays(1), _cursor.Refresh());

        _cursor.Select(Today);
        _time.Advance(TimeSpan.FromDays(1));

        Assert.Equal(Today, _cursor.Refresh());
    }
}
