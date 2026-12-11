using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PlayerServiceTests : IAsyncDisposable
{
    private readonly TestDatabase _db = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Choices_ShowThePrimaryPersonWithPhotoAndAGuest()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true, PhotoPath = "/data/maria.jpg" });
        var service = new PlayerService(_db.People, NullLogger<PlayerService>.Instance);

        var choices = await service.GetChoicesAsync();

        Assert.Equal(new ActivePlayer(PlayerKind.MainUser, "Maria Huber", "/data/maria.jpg"), choices.MainUser);
        Assert.Equal("MH", choices.MainUser.Initials);
        Assert.True(choices.MainUser.HasPhoto);
        Assert.Equal(PlayerKind.Guest, choices.Guest.Kind);
        Assert.Equal("Gast", choices.Guest.DisplayName);
        Assert.False(choices.Guest.IsMainUser);
    }

    [Fact]
    public async Task Choices_WithoutAPrimaryPersonUseANeutralName()
    {
        var service = new PlayerService(_db.People, NullLogger<PlayerService>.Instance);

        var choices = await service.GetChoicesAsync();

        Assert.Equal("Ich", choices.MainUser.DisplayName);
        Assert.False(choices.MainUser.HasPhoto);
    }

    [Fact]
    public async Task Choices_SurviveABrokenRepository()
    {
        var service = new PlayerService(new BrokenPeople(), NullLogger<PlayerService>.Instance);

        var choices = await service.GetChoicesAsync();

        Assert.Equal(PlayerKind.MainUser, choices.MainUser.Kind);
    }

    [Fact]
    public void Select_ChangesThePlayerAndRaisesTheEventOnlyOnChange()
    {
        var service = new PlayerService(_db.People, NullLogger<PlayerService>.Instance);
        var raised = 0;
        service.PlayerChanged += (_, _) => raised++;
        var guest = new ActivePlayer(PlayerKind.Guest, "Gast", null);

        service.Select(guest);
        service.Select(guest with { });

        Assert.Equal(guest, service.Current);
        Assert.Equal(1, raised);
    }

    private sealed class BrokenPeople : IPersonRepository
    {
        public Task<Person?> GetPrimaryPersonAsync() => throw new InvalidOperationException("broken");

        public Task<IReadOnlyList<Person>> GetPeopleAsync() => throw new NotSupportedException();

        public Task<Person?> GetPersonAsync(Guid id) => throw new NotSupportedException();

        public Task SavePersonAsync(Person person) => throw new NotSupportedException();

        public Task DeletePersonAsync(Guid id) => throw new NotSupportedException();
    }
}
