using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Tests;

/// <summary>Covers the time-of-day greeting of the start page (issue #29).</summary>
public class DashboardGreetingTests
{
    [Theory]
    [InlineData(6, 0, "Guten Morgen, Maria", "Guten Morgen")]
    [InlineData(8, 30, "Guten Morgen, Maria", "Guten Morgen")]
    [InlineData(11, 59, "Guten Morgen, Maria", "Guten Morgen")]
    [InlineData(12, 0, "Hallo, schönen Nachmittag", "Hallo, schönen Nachmittag")]
    [InlineData(15, 0, "Hallo, schönen Nachmittag", "Hallo, schönen Nachmittag")]
    [InlineData(17, 59, "Hallo, schönen Nachmittag", "Hallo, schönen Nachmittag")]
    [InlineData(18, 0, "Guten Abend, Maria", "Guten Abend")]
    [InlineData(20, 15, "Guten Abend, Maria", "Guten Abend")]
    [InlineData(21, 59, "Guten Abend, Maria", "Guten Abend")]
    [InlineData(22, 0, "Noch wach, Maria?", "Noch wach?")]
    [InlineData(23, 59, "Noch wach, Maria?", "Noch wach?")]
    [InlineData(0, 0, "Noch wach, Maria?", "Noch wach?")]
    [InlineData(3, 0, "Noch wach, Maria?", "Noch wach?")]
    [InlineData(5, 59, "Noch wach, Maria?", "Noch wach?")]
    public void For_UsesTheGreetingOfTheTimeOfDay(int hour, int minute, string withName, string withoutName)
    {
        var time = new DateTime(2026, 12, 12, hour, minute, 0);

        Assert.Equal(withName, DashboardGreeting.For(time, "Maria"));
        Assert.Equal(withoutName, DashboardGreeting.For(time, null));
        Assert.Equal(withoutName, DashboardGreeting.For(time, "   "));
    }
}
