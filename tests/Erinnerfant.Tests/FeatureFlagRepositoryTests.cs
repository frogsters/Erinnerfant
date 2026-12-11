using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class FeatureFlagRepositoryTests
{
    [Fact]
    public async Task OpeningAVersion12Database_AddsFeatureTablesAndKeepsExistingData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v12-features-{Guid.NewGuid():N}.db3");
        var personId = Guid.NewGuid();
        var listId = Guid.NewGuid();
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTablesAsync<Person, Event, Appointment, RecallTask>();
            await legacy.CreateTablesAsync<List, ListItem>();
            await legacy.InsertAsync(new Person { Id = personId, Name = "Maria", IsPrimaryUser = true });
            await legacy.InsertAsync(new List { Id = listId, Title = "Einkauf", Type = ListType.Shopping });
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var db = await provider.GetConnectionAsync();
                var tables = await db.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'table'");

                Assert.Contains(nameof(FeaturePackage), tables);
                Assert.Contains(nameof(FeatureFlag), tables);
                Assert.Empty(await new FeatureFlagRepository(provider).GetPackagesAsync());
                Assert.Equal("Maria", (await new PersonRepository(provider).GetPrimaryPersonAsync())?.Name);
                Assert.Equal("Einkauf", (await new ListRepository(provider).GetListAsync(listId))?.Title);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task SaveAsync_PersistsPackagesWithTheirFlags()
    {
        await using var db = new TestDatabase();
        var basePackage = new FeaturePackage { Id = Guid.NewGuid(), Name = "Base", IsEnabled = true };
        var ai = new FeaturePackage { Id = Guid.NewGuid(), Name = "AiHelper", IsEnabled = false };
        var flags = new[]
        {
            new FeatureFlag { Id = Guid.NewGuid(), Name = "Lists", IsEnabled = true, PackageId = basePackage.Id },
            new FeatureFlag { Id = Guid.NewGuid(), Name = "AiOcr", IsEnabled = false, PackageId = ai.Id }
        };

        await db.Features.SaveAsync(new[] { basePackage, ai }, flags);
        var packages = (await db.Features.GetPackagesAsync()).ToDictionary(p => p.Name);

        Assert.True(packages["Base"].IsEnabled);
        Assert.False(packages["AiHelper"].IsEnabled);
        Assert.Equal("Lists", Assert.Single(packages["Base"].Features).Name);
        var ocr = Assert.Single(packages["AiHelper"].Features);
        Assert.Equal("AiOcr", ocr.Name);
        Assert.False(ocr.IsEnabled);
    }

    [Fact]
    public async Task SaveAsync_UpdatesExistingRows()
    {
        await using var db = new TestDatabase();
        var package = new FeaturePackage { Id = Guid.NewGuid(), Name = "Base", IsEnabled = true };
        var flag = new FeatureFlag { Id = Guid.NewGuid(), Name = "Lists", IsEnabled = true, PackageId = package.Id };
        await db.Features.SaveAsync(new[] { package }, new[] { flag });

        package.IsEnabled = false;
        flag.IsEnabled = false;
        await db.Features.SaveAsync(new[] { package }, new[] { flag });

        var stored = Assert.Single(await db.Features.GetPackagesAsync());
        Assert.False(stored.IsEnabled);
        Assert.False(Assert.Single(stored.Features).IsEnabled);
    }
}
