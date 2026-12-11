using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class EmergencyRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task SavedAlert_IsLoadedWithItsLocationAndStatus()
    {
        var alert = CreateAlert(Now, EmergencyAlertStatus.Sent);
        alert.Latitude = 48.2082;
        alert.Longitude = 16.3738;
        alert.AccuracyMeters = 12.5;
        alert.LocationTimestampUtc = Now.AddMinutes(-1);
        alert.IsLastKnownLocation = true;
        alert.SentAtUtc = Now.AddSeconds(2);

        await _db.EmergencyAlerts.SaveAsync(alert);
        var loaded = await _db.EmergencyAlerts.GetAsync(alert.Id);

        Assert.NotNull(loaded);
        Assert.True(loaded.HasLocation);
        Assert.Equal(48.2082, loaded.Latitude);
        Assert.Equal(16.3738, loaded.Longitude);
        Assert.Equal(12.5, loaded.AccuracyMeters);
        Assert.True(loaded.IsLastKnownLocation);
        Assert.Equal(EmergencyAlertStatus.Sent, loaded.Status);
        Assert.Equal(alert.RecipientIds, loaded.RecipientIds);
    }

    [Fact]
    public async Task SavingAgain_UpdatesTheStatusInsteadOfAddingARow()
    {
        var alert = CreateAlert(Now, EmergencyAlertStatus.Pending);
        await _db.EmergencyAlerts.SaveAsync(alert);

        alert.Status = EmergencyAlertStatus.QueuedOffline;
        alert.IsCallPlaced = true;
        await _db.EmergencyAlerts.SaveAsync(alert);

        var loaded = Assert.Single(await _db.EmergencyAlerts.GetRecentAsync(10));
        Assert.Equal(EmergencyAlertStatus.QueuedOffline, loaded.Status);
        Assert.True(loaded.IsCallPlaced);
        Assert.False(loaded.HasLocation);
    }

    [Fact]
    public async Task GetRecent_ReturnsTheNewestFirst()
    {
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddHours(-2), EmergencyAlertStatus.Sent, "old"));
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now, EmergencyAlertStatus.Sent, "new"));
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddHours(-1), EmergencyAlertStatus.Sent, "middle"));

        var recent = await _db.EmergencyAlerts.GetRecentAsync(2);

        Assert.Equal(new[] { "new", "middle" }, recent.Select(a => a.Message));
    }

    [Fact]
    public async Task GetQueued_ReturnsOnlyQueuedAlertsSinceTheGivenTimeOldestFirst()
    {
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddHours(-3), EmergencyAlertStatus.QueuedOffline, "stale"));
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddMinutes(-10), EmergencyAlertStatus.QueuedOffline, "second"));
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddMinutes(-20), EmergencyAlertStatus.QueuedOffline, "first"));
        await _db.EmergencyAlerts.SaveAsync(CreateAlert(Now.AddMinutes(-5), EmergencyAlertStatus.Sent, "sent"));

        var queued = await _db.EmergencyAlerts.GetQueuedAsync(Now.AddHours(-1));

        Assert.Equal(new[] { "first", "second" }, queued.Select(a => a.Message));
    }

    [Fact]
    public async Task Settings_DefaultToNoAutomaticCall()
    {
        var settings = await _db.EmergencySettings.GetAsync();

        Assert.False(settings.IsAutoCallEnabled);
        Assert.Null(settings.EmergencyPhoneNumber);
        Assert.False(settings.ShouldAutoCall);
    }

    [Fact]
    public async Task Settings_AreStoredInASingleRow()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyContactName = "Anna", EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true });
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { Id = 99, EmergencyContactName = "Peter", EmergencyPhoneNumber = "+436649876543", IsAutoCallEnabled = true });

        var settings = await _db.EmergencySettings.GetAsync();
        var connection = await _db.Provider.GetConnectionAsync();

        Assert.Equal("Peter", settings.EmergencyContactName);
        Assert.True(settings.ShouldAutoCall);
        Assert.Equal(1, await connection.Table<EmergencySettings>().CountAsync());
    }

    [Fact]
    public async Task OpeningADatabaseWithoutEmergencyTables_KeepsTheDataAndAddsThem()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v16-{Guid.NewGuid():N}.db3");
        var personId = Guid.NewGuid();
        try
        {
            // The schema up to the diary (#19): the people and contact tables, but no emergency tables (#21).
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(Person), typeof(Event), typeof(SocialContact), typeof(ContactPhoneNumber));
            await legacy.InsertAsync(new Person { Id = personId, Name = "Anna", Role = PersonRole.Admin });
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                Assert.Equal(PersonRole.Admin, (await new PersonRepository(provider).GetPersonAsync(personId))?.Role);

                var alerts = new EmergencyAlertRepository(provider);
                Assert.Empty(await alerts.GetRecentAsync(5));
                await alerts.SaveAsync(CreateAlert(Now, EmergencyAlertStatus.Sent));
                Assert.Single(await alerts.GetRecentAsync(5));
                Assert.False((await new EmergencySettingsStore(provider).GetAsync()).IsAutoCallEnabled);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static EmergencyAlertRecord CreateAlert(DateTime createdAtUtc, EmergencyAlertStatus status, string? message = null) => new()
    {
        Id = Guid.NewGuid(),
        CreatedAtUtc = createdAtUtc,
        RecipientIds = $"{Guid.NewGuid()},{Guid.NewGuid()}",
        Message = message,
        Status = status
    };
}
