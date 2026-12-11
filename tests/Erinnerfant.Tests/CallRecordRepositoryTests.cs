using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class CallRecordRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime CallTime = new(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task TryAddAsync_NewCall_StoresAllFields()
    {
        var personId = Guid.NewGuid();
        var record = NewRecord("42");
        record.PersonId = personId;
        record.NotifiedAtUtc = CallTime.AddMinutes(10);

        Assert.True(await _db.Calls.TryAddAsync(record));

        var stored = await _db.Calls.GetAsync(record.Id);
        Assert.NotNull(stored);
        Assert.Equal("42", stored!.ExternalCallId);
        Assert.Equal("+43 664 1234567", stored.PhoneNumber);
        Assert.Equal("Anna", stored.ContactName);
        Assert.Equal(125, stored.DurationSeconds);
        Assert.Equal(CallDirection.Incoming, stored.Direction);
        Assert.Equal(CallTime, stored.TimestampUtc);
        Assert.Equal(personId, stored.PersonId);
        Assert.Equal(CallTime.AddMinutes(10), stored.NotifiedAtUtc);
        Assert.False(stored.IsManual);
    }

    [Fact]
    public async Task TryAddAsync_SameExternalCallTwice_KeepsOnlyTheFirst()
    {
        var first = NewRecord("42");
        var duplicate = NewRecord("42");

        Assert.True(await _db.Calls.TryAddAsync(first));
        Assert.False(await _db.Calls.TryAddAsync(duplicate));

        Assert.Equal(first.Id, (await _db.Calls.GetByExternalIdAsync("42"))?.Id);
        Assert.Null(await _db.Calls.GetAsync(duplicate.Id));
    }

    [Fact]
    public async Task TryAddAsync_ManualCalls_DoNotCollide()
    {
        var first = NewRecord(externalCallId: null);
        var second = NewRecord(externalCallId: null);

        Assert.True(await _db.Calls.TryAddAsync(first));
        Assert.True(await _db.Calls.TryAddAsync(second));
        Assert.True((await _db.Calls.GetAsync(second.Id))!.IsManual);
    }

    [Fact]
    public async Task GetByExternalIdsAsync_ReturnsOnlyKnownCalls()
    {
        await _db.Calls.TryAddAsync(NewRecord("1"));
        await _db.Calls.TryAddAsync(NewRecord("3"));

        var found = await _db.Calls.GetByExternalIdsAsync(new[] { "1", "2", "3" });

        Assert.Equal(new[] { "1", "3" }, found.Keys.Order());
        Assert.Empty(await _db.Calls.GetByExternalIdsAsync(Array.Empty<string>()));
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingRecord()
    {
        var record = NewRecord("7");
        await _db.Calls.TryAddAsync(record);
        var personId = Guid.NewGuid();

        record.PersonId = personId;
        await _db.Calls.SaveAsync(record);

        Assert.Equal(personId, (await _db.Calls.GetAsync(record.Id))?.PersonId);
    }

    [Fact]
    public void FromEntry_CopiesTheCallLogEntry()
    {
        var entry = new CallLogEntry
        {
            ExternalCallId = "9",
            PhoneNumber = "0664 1",
            ContactName = "Franz",
            DurationSeconds = 60,
            Direction = CallDirection.Outgoing,
            TimestampUtc = CallTime
        };
        var personId = Guid.NewGuid();

        var record = CallRecord.FromEntry(entry, personId);

        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Equal("9", record.ExternalCallId);
        Assert.Equal("0664 1", record.PhoneNumber);
        Assert.Equal("Franz", record.ContactName);
        Assert.Equal(60, record.DurationSeconds);
        Assert.Equal(CallDirection.Outgoing, record.Direction);
        Assert.Equal(CallTime, record.TimestampUtc);
        Assert.Equal(personId, record.PersonId);
        Assert.Null(record.NotifiedAtUtc);
    }

    [Theory]
    [InlineData(CallDirection.Incoming, 30, true)]
    [InlineData(CallDirection.Outgoing, 1, true)]
    [InlineData(CallDirection.Outgoing, 0, false)]
    [InlineData(CallDirection.Missed, 0, false)]
    [InlineData(CallDirection.Unknown, 20, false)]
    public void IsCompletedConversation_RequiresAnsweredOrMadeCallWithTalkTime(CallDirection direction, int seconds, bool expected)
    {
        var entry = new CallLogEntry { ExternalCallId = "1", Direction = direction, DurationSeconds = seconds, TimestampUtc = CallTime };

        Assert.Equal(expected, entry.IsCompletedConversation);
        Assert.Equal(CallTime.AddSeconds(seconds), entry.EndedAtUtc);
    }

    [Fact]
    public async Task GetSince_ReturnsCallsFromTheGivenInstantOldestFirst()
    {
        var older = NewRecord("1");
        older.TimestampUtc = CallTime.AddDays(-10);
        var newer = NewRecord("2");
        var newest = NewRecord(null);
        newest.TimestampUtc = CallTime.AddHours(1);
        await _db.Calls.SaveAsync(newest);
        await _db.Calls.SaveAsync(older);
        await _db.Calls.SaveAsync(newer);

        var calls = await _db.Calls.GetSinceAsync(CallTime);

        Assert.Equal(new[] { newer.Id, newest.Id }, calls.Select(c => c.Id));
    }

    [Fact]
    public async Task GetBetween_ReturnsCallsOfTheHalfOpenPeriodOldestFirst()
    {
        var before = NewRecord("1");
        before.TimestampUtc = CallTime.AddTicks(-1);
        var first = NewRecord("2");
        var second = NewRecord("3");
        second.TimestampUtc = CallTime.AddHours(23);
        var atEnd = NewRecord("4");
        atEnd.TimestampUtc = CallTime.AddDays(1);
        foreach (var record in new[] { atEnd, second, before, first })
        {
            await _db.Calls.SaveAsync(record);
        }

        var calls = await _db.Calls.GetBetweenAsync(CallTime, CallTime.AddDays(1));

        Assert.Equal(new[] { first.Id, second.Id }, calls.Select(c => c.Id));
    }

    private static CallRecord NewRecord(string? externalCallId) => new()
    {
        Id = Guid.NewGuid(),
        ExternalCallId = externalCallId,
        PhoneNumber = "+43 664 1234567",
        ContactName = "Anna",
        DurationSeconds = 125,
        Direction = CallDirection.Incoming,
        TimestampUtc = CallTime
    };
}
