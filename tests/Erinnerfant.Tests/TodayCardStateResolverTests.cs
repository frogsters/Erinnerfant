using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Dashboard;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

public sealed class TodayCardStateResolverTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Fact]
    public void NoEntries_AreEmpty() =>
        Assert.Equal(TodayCardState.Empty, TodayCardStateResolver.Resolve([], Today));

    [Fact]
    public void OnlyContactsAndOtherDays_AreStillEmpty()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Contact, Today, "Anna", 9),
            Create(DataPoolSourceKind.Appointment, Today.AddDays(-1), "Arzt", 10)
        };

        Assert.Equal(TodayCardState.Empty, TodayCardStateResolver.Resolve(entries, Today));
    }

    [Theory]
    [InlineData(DataPoolSourceKind.Appointment)]
    [InlineData(DataPoolSourceKind.Call)]
    [InlineData(DataPoolSourceKind.Place)]
    public void EntriesWithoutANote_AreNoNote(DataPoolSourceKind kind) =>
        Assert.Equal(TodayCardState.NoNote, TodayCardStateResolver.Resolve([Create(kind, Today, "Etwas", 10)], Today));

    [Theory]
    [InlineData(EventSource.Manual)]
    [InlineData(EventSource.Voice)]
    public void TypedOrSpokenEvents_AreAPersonalNote(EventSource source)
    {
        var entries = new[] { Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10), Event(source) };

        Assert.Equal(TodayCardState.HasNote, TodayCardStateResolver.Resolve(entries, Today));
    }

    [Theory]
    [InlineData(EventSource.Calendar)]
    [InlineData(EventSource.CallLog)]
    [InlineData(EventSource.List)]
    public void AutomaticEvents_AreNoPersonalNote(EventSource source) =>
        Assert.Equal(TodayCardState.NoNote, TodayCardStateResolver.Resolve([Event(source)], Today));

    [Fact]
    public void ANoteOfYesterday_DoesNotCountToday()
    {
        var yesterday = Create(DataPoolSourceKind.Event, Today.AddDays(-1), "Gestern", 10) with { EventSource = EventSource.Manual };

        Assert.Equal(TodayCardState.Empty, TodayCardStateResolver.Resolve([yesterday], Today));
    }

    private static DataPoolEntry Event(EventSource source) =>
        Create(DataPoolSourceKind.Event, Today, "Blumen gegossen", 11) with { EventSource = source };
}
