using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Tests;

public sealed class TodayPromptProviderTests
{
    private static readonly DateOnly Day = new(2026, 12, 12);
    private readonly TodayPromptProvider _provider = new();

    [Theory]
    [InlineData(TodayCardState.Empty, 8)]
    [InlineData(TodayCardState.NoNote, 5)]
    public void EachDayOfACycle_GetsAnotherText(TodayCardState state, int count)
    {
        var texts = Enumerable.Range(0, count).Select(offset => _provider.GetPrompt(state, Day.AddDays(offset))).ToList();

        Assert.Equal(count, texts.Distinct().Count());
        Assert.All(texts, text => Assert.False(string.IsNullOrWhiteSpace(text)));
    }

    [Theory]
    [InlineData(TodayCardState.Empty)]
    [InlineData(TodayCardState.NoNote)]
    public void TheCycle_StartsOverAfterTheLastText(TodayCardState state)
    {
        var count = state == TodayCardState.Empty ? TodayPromptProvider.EmptyPromptCount : TodayPromptProvider.InvitationPromptCount;

        Assert.Equal(_provider.GetPrompt(state, Day), _provider.GetPrompt(state, Day.AddDays(count)));
    }

    [Fact]
    public void TheSameDay_AlwaysGetsTheSameText()
    {
        Assert.Equal(_provider.GetPrompt(TodayCardState.Empty, Day), _provider.GetPrompt(TodayCardState.Empty, Day));
        Assert.Equal(_provider.GetPrompt(TodayCardState.NoNote, Day), _provider.GetPrompt(TodayCardState.NoNote, Day));
    }

    [Fact]
    public void NextDay_ChangesTheText()
    {
        Assert.NotEqual(_provider.GetPrompt(TodayCardState.Empty, Day), _provider.GetPrompt(TodayCardState.Empty, Day.AddDays(1)));
        Assert.NotEqual(_provider.GetPrompt(TodayCardState.NoNote, Day), _provider.GetPrompt(TodayCardState.NoNote, Day.AddDays(1)));
    }

    [Fact]
    public void ADayWithANote_NeedsNoInvitation() =>
        Assert.Equal(string.Empty, _provider.GetPrompt(TodayCardState.HasNote, Day));

    [Fact]
    public void TheQuestionOfTheIdea_IsPartOfTheEmptyDayTexts()
    {
        var texts = Enumerable.Range(0, TodayPromptProvider.EmptyPromptCount).Select(i => _provider.GetPrompt(TodayCardState.Empty, Day.AddDays(i)));

        Assert.Contains(AppResources.TodayPromptEmpty1, texts);
        Assert.Equal("Ist heute wirklich noch gar nichts passiert?", AppResources.TodayPromptEmpty1);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(5, 8, 5)]
    public void GetIndex_IsStableAndInRange(int dayNumber, int count, int expected)
    {
        var day = DateOnly.FromDayNumber(dayNumber * count + expected);

        Assert.Equal(expected, TodayPromptProvider.GetIndex(day, count));
    }

    [Fact]
    public void GetIndex_RejectsAnEmptyList() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TodayPromptProvider.GetIndex(Day, 0));
}
