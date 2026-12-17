using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Navigation;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The bottom navigation the admin configures: Start fixed, up to four more entries (issue #98).</summary>
public sealed class Issue98BottomNavigationTests
{
    private static readonly BottomNavigationItem[] DefaultItems =
        [BottomNavigationItem.Tasks, BottomNavigationItem.Appointments, BottomNavigationItem.Lists, BottomNavigationItem.Phone];

    // ---- Menu rules ----

    [Fact]
    public void Default_IsTasksAppointmentsListsAndPhone_WithoutTheDiary()
    {
        Assert.Equal(DefaultItems, BottomNavigationMenu.Default);
        Assert.DoesNotContain(BottomNavigationItem.Diary, BottomNavigationMenu.Default);
        Assert.Contains(BottomNavigationItem.Diary, BottomNavigationMenu.AllItems);
        Assert.Contains(BottomNavigationItem.Games, BottomNavigationMenu.AllItems);
        Assert.DoesNotContain(BottomNavigationItem.Games, BottomNavigationMenu.Default);
    }

    [Fact]
    public void Routes_StartWithTheFixedStartEntryAndFollowTheChoice()
    {
        var routes = BottomNavigationMenu.GetRoutes([BottomNavigationItem.Games, BottomNavigationItem.Diary]);

        Assert.Equal([Routes.Main, Routes.Games, Routes.Diary], routes);
    }

    [Fact]
    public void Routes_OfTheDefault_HaveFiveEntriesWithThePhoneLast()
    {
        var routes = BottomNavigationMenu.GetRoutes(BottomNavigationMenu.Default);

        Assert.Equal([Routes.Main, Routes.Tasks, Routes.Appointments, Routes.Lists, Routes.PhoneTab], routes);
    }

    [Fact]
    public void Routes_InTheKioskMode_KeepThePhone()
    {
        // Issue #97: the phone entry opens the own phone page, so the routes no longer depend on the kiosk mode.
        Assert.Single(typeof(BottomNavigationMenu).GetMethod(nameof(BottomNavigationMenu.GetRoutes))!.GetParameters());
        Assert.Contains(Routes.PhoneTab, BottomNavigationMenu.GetRoutes(BottomNavigationMenu.Default));
    }

    [Fact]
    public void Routes_NeverHoldMoreThanFiveEntries()
    {
        var routes = BottomNavigationMenu.GetRoutes(BottomNavigationMenu.AllItems);

        Assert.Equal(1 + BottomNavigationMenu.MaxItems, routes.Count);
        Assert.Equal(Routes.Main, routes[0]);
    }

    [Fact]
    public void EveryEntryHasADifferentRoute()
    {
        var routes = BottomNavigationMenu.AllItems.Select(BottomNavigationMenu.GetRoute).ToList();

        Assert.Equal(routes.Count, routes.Distinct().Count());
        Assert.DoesNotContain(Routes.Main, routes);
    }

    [Fact]
    public void Normalize_DropsRepeatedEntriesAndKeepsTheFirstFour()
    {
        var result = BottomNavigationMenu.Normalize(
        [
            BottomNavigationItem.Lists, BottomNavigationItem.Lists, BottomNavigationItem.Games, BottomNavigationItem.Tasks,
            BottomNavigationItem.Diary, BottomNavigationItem.Phone, (BottomNavigationItem)99
        ]);

        Assert.Equal([BottomNavigationItem.Lists, BottomNavigationItem.Games, BottomNavigationItem.Tasks, BottomNavigationItem.Diary], result);
    }

    // ---- Stored choice ----

    [Fact]
    public void Parse_WithoutStoredValue_GivesTheDefault() =>
        Assert.Equal(DefaultItems, BottomNavigationMenu.Parse(null, NullLogger.Instance));

    [Fact]
    public void Parse_ReadsAValidChoiceInItsOrder() =>
        Assert.Equal(
            [BottomNavigationItem.Games, BottomNavigationItem.Tasks],
            BottomNavigationMenu.Parse(" Games , Tasks ", NullLogger.Instance));

    [Fact]
    public void Parse_AnEmptyValueIsTheChoiceOfOnlyStart() =>
        Assert.Empty(BottomNavigationMenu.Parse(string.Empty, NullLogger.Instance));

    [Theory]
    [InlineData("Tasks,Unbekannt")]
    [InlineData("Tasks,Tasks")]
    [InlineData("Tasks,Diary,Appointments,Lists,Phone")]
    [InlineData("1,2")]
    public void Parse_AnInvalidValueGivesTheDefault(string stored) =>
        Assert.Equal(DefaultItems, BottomNavigationMenu.Parse(stored, NullLogger.Instance));

    [Fact]
    public void Format_AndParse_RoundTrip()
    {
        BottomNavigationItem[] choice = [BottomNavigationItem.Diary, BottomNavigationItem.Phone];

        Assert.Equal(choice, BottomNavigationMenu.Parse(BottomNavigationMenu.Format(choice), NullLogger.Instance));
        Assert.False(BottomNavigationMenu.IsDefault(choice));
        Assert.True(BottomNavigationMenu.IsDefault(DefaultItems));
    }

    // ---- Edits ----

    [Fact]
    public void Add_AppendsAtTheEnd_AndIgnoresRepeatsAndAFullBar()
    {
        var added = BottomNavigationMenu.Add([BottomNavigationItem.Tasks], BottomNavigationItem.Games);

        Assert.Equal([BottomNavigationItem.Tasks, BottomNavigationItem.Games], added);
        Assert.Equal(added, BottomNavigationMenu.Add(added, BottomNavigationItem.Games));
        Assert.Equal(DefaultItems, BottomNavigationMenu.Add(DefaultItems, BottomNavigationItem.Diary));
    }

    [Fact]
    public void Remove_TakesTheEntryOut() =>
        Assert.Equal(
            [BottomNavigationItem.Tasks, BottomNavigationItem.Lists, BottomNavigationItem.Phone],
            BottomNavigationMenu.Remove(DefaultItems, BottomNavigationItem.Appointments));

    [Fact]
    public void Move_ChangesTheOrderAndStopsAtTheEnds()
    {
        Assert.Equal(
            [BottomNavigationItem.Appointments, BottomNavigationItem.Tasks, BottomNavigationItem.Lists, BottomNavigationItem.Phone],
            BottomNavigationMenu.Move(DefaultItems, BottomNavigationItem.Appointments, -1));
        Assert.Equal(DefaultItems, BottomNavigationMenu.Move(DefaultItems, BottomNavigationItem.Tasks, -1));
        Assert.Equal(DefaultItems, BottomNavigationMenu.Move(DefaultItems, BottomNavigationItem.Phone, 1));
        Assert.Equal(DefaultItems, BottomNavigationMenu.Move(DefaultItems, BottomNavigationItem.Games, 1));
    }

    [Fact]
    public void Addable_ListsTheEntriesNotInTheBar() =>
        Assert.Equal(
            [BottomNavigationItem.Diary, BottomNavigationItem.Games, BottomNavigationItem.Contacts],
            BottomNavigationMenu.GetAddable(DefaultItems));

    // ---- Service ----

    [Fact]
    public void Service_StartsWithTheStoredChoice_AndFallsBackToTheDefault()
    {
        Assert.Equal(DefaultItems, new Store().Service.Current);
        Assert.False(new Store().Service.IsCustom);
        Assert.Equal([BottomNavigationItem.Games], new Store("Games").Service.Current);
        Assert.Equal(DefaultItems, new Store("kaputt").Service.Current);
    }

    [Fact]
    public void Service_SavesAndRaisesChanged()
    {
        var store = new Store();
        IReadOnlyList<BottomNavigationItem>? raised = null;
        store.Service.Changed += (_, items) => raised = items;

        store.Service.Save([BottomNavigationItem.Lists, BottomNavigationItem.Lists, BottomNavigationItem.Diary]);

        Assert.Equal([BottomNavigationItem.Lists, BottomNavigationItem.Diary], store.Service.Current);
        Assert.Equal(store.Service.Current, raised);
        Assert.Equal("Lists,Diary", store.Values[BottomNavigationMenu.StorageKey]);
        Assert.True(store.Service.IsCustom);
        Assert.Equal([BottomNavigationItem.Lists, BottomNavigationItem.Diary], new Store(store.Values[BottomNavigationMenu.StorageKey]!).Service.Current);
    }

    [Fact]
    public void Service_CanStoreAnEmptyChoice_AndResetRemovesIt()
    {
        var store = new Store();

        store.Service.Save([]);
        Assert.Empty(store.Service.Current);
        Assert.Equal(string.Empty, store.Values[BottomNavigationMenu.StorageKey]);
        Assert.Empty(new Store(string.Empty).Service.Current);

        store.Service.Reset();
        Assert.Equal(DefaultItems, store.Service.Current);
        Assert.False(store.Values.ContainsKey(BottomNavigationMenu.StorageKey));
    }

    internal sealed class Store
    {
        public Store(string? stored = null)
        {
            if (stored is not null)
            {
                Values[BottomNavigationMenu.StorageKey] = stored;
            }

            Service = new TestService(Values);
        }

        public Dictionary<string, string?> Values { get; } = new();

        public IBottomNavigationService Service { get; }
    }

    private sealed class TestService(Dictionary<string, string?> values)
        : BottomNavigationService(
            key => values.GetValueOrDefault(key),
            (key, value) =>
            {
                if (value is null)
                {
                    values.Remove(key);
                }
                else
                {
                    values[key] = value;
                }
            },
            NullLogger.Instance);
}
