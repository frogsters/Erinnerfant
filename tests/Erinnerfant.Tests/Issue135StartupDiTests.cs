using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

/// <summary>
/// Regression tests for issue #135: missing <c>Launcher.Default</c> DI registration for <c>MauiEmailLauncher</c>
/// and in-place SQLite migration of pre-1.27.21 databases.
/// </summary>
public sealed class Issue135StartupDiTests
{
    [Fact]
    public void MauiProgram_RegistersLauncherDefault_ForMauiEmailLauncher()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Contains("AddSingleton<IEmailLauncher, MauiEmailLauncher>()", program, StringComparison.Ordinal);
        Assert.Contains("AddSingleton(Launcher.Default)", program, StringComparison.Ordinal);
    }

    [Fact]
    public void MauiProgram_RegistersAllMauiEssentialsUsedByAdapters()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        var required = new[]
        {
            "AddSingleton(Map.Default)",
            "AddSingleton(Browser.Default)",
            "AddSingleton(Launcher.Default)",
            "AddSingleton(Geocoding.Default)",
            "AddSingleton(Geolocation.Default)",
            "AddSingleton(Preferences.Default)",
            "AddSingleton(SecureStorage.Default)",
            "AddSingleton(TextToSpeech.Default)",
            "AddSingleton(SpeechToText.Default)",
            "AddSingleton(Connectivity.Current)",
        };

        foreach (var registration in required)
        {
            Assert.Contains(registration, program, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task SqliteConnectionProvider_UpgradesExistingDatabaseWithoutGalleryTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-upgrade-{Guid.NewGuid():N}.db3");
        try
        {
            // Seed a database matching an older installation (before #128 galleries existed).
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTableAsync<Person>();
            await legacy.CreateTableAsync<Event>();
            await legacy.CreateTableAsync<CallRecord>();
            await legacy.CreateTableAsync<FeatureFlag>();

            var primary = new Person
            {
                Id = Guid.NewGuid(),
                Name = "Maria",
                BirthDate = new DateTime(1945, 5, 12),
                IsPrimaryUser = true,
                Role = PersonRole.User,
            };
            await legacy.InsertAsync(primary);
            await legacy.CloseAsync();

            // Open through the current SqliteConnectionProvider (adds PhotoGallery and GalleryPhoto tables).
            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(path),
                NullLogger<SqliteConnectionProvider>.Instance);
            var db = await provider.GetConnectionAsync();

            var loadedPrimary = await db.Table<Person>().Where(p => p.IsPrimaryUser).FirstOrDefaultAsync();
            Assert.NotNull(loadedPrimary);
            Assert.Equal("Maria", loadedPrimary!.Name);

            var galleries = await db.Table<PhotoGallery>().ToListAsync();
            var photos = await db.Table<GalleryPhoto>().ToListAsync();
            Assert.Empty(galleries);
            Assert.Empty(photos);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
