using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class EventSourceTests
{
    [Theory]
    [InlineData(EventSource.Manual, 0)]
    [InlineData(EventSource.Voice, 1)]
    [InlineData(EventSource.Calendar, 2)]
    [InlineData(EventSource.CallLog, 3)]
    [InlineData(EventSource.List, 4)]
    public void StoredValues_NeverChange(EventSource source, int storedValue)
    {
        Assert.Equal(storedValue, (int)source);
    }
}
