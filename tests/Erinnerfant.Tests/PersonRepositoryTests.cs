using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class PersonRepositoryTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task GetPeopleAsync_ReturnsPrimaryUserFirstThenByName()
    {
        await _db.People.SavePersonAsync(NewPerson("Thomas"));
        await _db.People.SavePersonAsync(NewPerson("Maria", isPrimary: true));
        await _db.People.SavePersonAsync(NewPerson("anna"));

        var names = (await _db.People.GetPeopleAsync()).Select(p => p.Name);

        Assert.Equal(new[] { "Maria", "anna", "Thomas" }, names);
    }

    [Fact]
    public async Task SavePersonAsync_UpdatesNameRelationshipAndRole()
    {
        var person = NewPerson("Thomas");
        await _db.People.SavePersonAsync(person);

        person.Name = "Tom";
        person.Relationship = "Sohn";
        person.Role = PersonRole.Admin;
        await _db.People.SavePersonAsync(person);

        var stored = await _db.People.GetPersonAsync(person.Id);
        Assert.Equal("Tom", stored?.Name);
        Assert.Equal("Sohn", stored?.Relationship);
        Assert.Equal(PersonRole.Admin, stored?.Role);
        Assert.Single(await _db.People.GetPeopleAsync());
    }

    [Fact]
    public async Task DeletePersonAsync_RemovesFamilyMember()
    {
        var person = NewPerson("Thomas");
        await _db.People.SavePersonAsync(person);

        await _db.People.DeletePersonAsync(person.Id);

        Assert.Null(await _db.People.GetPersonAsync(person.Id));
    }

    [Fact]
    public async Task DeletePersonAsync_PrimaryUser_ThrowsAndKeepsPerson()
    {
        var primary = NewPerson("Maria", isPrimary: true);
        await _db.People.SavePersonAsync(primary);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.People.DeletePersonAsync(primary.Id));
        Assert.NotNull(await _db.People.GetPrimaryPersonAsync());
    }

    [Fact]
    public async Task DeletePersonAsync_UnknownId_DoesNothing()
    {
        await _db.People.DeletePersonAsync(Guid.NewGuid());

        Assert.Empty(await _db.People.GetPeopleAsync());
    }

    private static Person NewPerson(string name, bool isPrimary = false) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        IsPrimaryUser = isPrimary
    };
}
