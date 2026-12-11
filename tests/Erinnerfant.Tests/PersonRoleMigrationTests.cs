using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class PersonRoleMigrationTests
{
    [Fact]
    public async Task OpeningADatabaseWithoutRoleColumn_KeepsPeopleAndAssignsUserRole()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v12-person-{Guid.NewGuid():N}.db3");
        var personId = Guid.NewGuid();
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.ExecuteAsync(
                "CREATE TABLE \"Person\" (\"Id\" varchar(36) PRIMARY KEY NOT NULL, \"Name\" varchar, " +
                "\"Relationship\" varchar, \"IsPrimaryUser\" integer)");
            await legacy.ExecuteAsync(
                "INSERT INTO \"Person\" (Id, Name, Relationship, IsPrimaryUser) VALUES (?, ?, ?, ?)",
                personId.ToString(), "Maria", null, 1);
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var person = await new DatabaseService(provider).GetPrimaryPersonAsync();

                Assert.NotNull(person);
                Assert.Equal(personId, person.Id);
                Assert.Equal("Maria", person.Name);
                Assert.Equal(PersonRole.User, person.Role);

                var db = await provider.GetConnectionAsync();
                var nullRoles = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Person WHERE Role IS NULL");
                Assert.Equal(0, nullRoles);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task SavedRole_IsPersisted()
    {
        await using var db = new TestDatabase();
        var person = new Person { Id = Guid.NewGuid(), Name = "Anna", IsPrimaryUser = true, Role = PersonRole.Admin };

        await db.Database.SavePersonAsync(person);

        Assert.Equal(PersonRole.Admin, (await db.Database.GetPrimaryPersonAsync())?.Role);
    }

    [Fact]
    public void NewPerson_DefaultsToUserRole()
    {
        Assert.Equal(PersonRole.User, new Person().Role);
        Assert.Equal(PersonRole.User, default(PersonRole));
    }
}
