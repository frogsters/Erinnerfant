using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;
using Xunit;

namespace Erinnerfant.Tests;

public sealed class Issue149HomeWidgetFoundationTests
{
    [Fact]
    public async Task Repository_PersistsOrdersReplacesAndReindexesOnDelete()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"erinnerfant-hw-{Guid.NewGuid():N}.db3");
        try
        {
            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(dbPath),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new HomeWidgetLayoutRepository(provider);
            var changedCount = 0;
            repo.LayoutChanged += (_, _) => changedCount++;

            Assert.False(await repo.HasAnyAsync());

            var first = new HomeWidgetInstance { TypeKey = HomeWidgetTypes.ClockTimeDate, Position = 0, Size = HomeWidgetSize.Small };
            var second = new HomeWidgetInstance { TypeKey = HomeWidgetTypes.ContactsFavorites, Position = 1, Size = HomeWidgetSize.Wide };
            var third = new HomeWidgetInstance { TypeKey = "future.unknownWidget", Position = 2, Size = HomeWidgetSize.Large };

            await repo.ReplaceAllAsync([first, second, third]);
            Assert.True(await repo.HasAnyAsync());
            Assert.Equal(1, changedCount);

            var all = await repo.GetAllAsync();
            Assert.Equal(3, all.Count);
            Assert.Equal(HomeWidgetTypes.ClockTimeDate, all[0].TypeKey);
            Assert.Equal(HomeWidgetTypes.ContactsFavorites, all[1].TypeKey);
            Assert.Equal("future.unknownWidget", all[2].TypeKey);

            // Deleting the middle row re-indexes remaining positions cleanly while keeping unknown types intact.
            await repo.DeleteAsync(all[1].Id);
            Assert.Equal(2, changedCount);

            var afterDelete = await repo.GetAllAsync();
            Assert.Equal(2, afterDelete.Count);
            Assert.Equal(0, afterDelete[0].Position);
            Assert.Equal(1, afterDelete[1].Position);
            Assert.Equal("future.unknownWidget", afterDelete[1].TypeKey);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Fact]
    public async Task SqliteConnectionProvider_UpgradesExistingDatabaseWithoutHomeWidgetTable()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"erinnerfant-hw-upg-{Guid.NewGuid():N}.db3");
        try
        {
            var legacy = new SQLiteAsyncConnection(dbPath);
            await legacy.CreateTableAsync<Person>();
            await legacy.InsertAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", IsPrimaryUser = true, Role = PersonRole.User });
            await legacy.CloseAsync();

            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(dbPath),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new HomeWidgetLayoutRepository(provider);
            Assert.False(await repo.HasAnyAsync());

            await repo.SaveAsync(new HomeWidgetInstance { TypeKey = HomeWidgetTypes.IconApp, Position = 0, Size = HomeWidgetSize.Small });
            var loaded = await repo.GetAllAsync();
            Assert.Single(loaded);
            Assert.Equal(HomeWidgetTypes.IconApp, loaded[0].TypeKey);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Fact]
    public async Task Migration_TransfersLegacyOrderFlagsContactsAndIsIdempotent()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"erinnerfant-hw-mig-{Guid.NewGuid():N}.db3");
        try
        {
            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(dbPath),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new HomeWidgetLayoutRepository(provider);

            var c1 = Guid.NewGuid();
            var c2 = Guid.NewGuid();
            var orderService = new FakeSectionOrderService(
            [
                DashboardSection.Appointments,
                DashboardSection.Contacts,
                DashboardSection.GalleryPhotos,
                DashboardSection.Lists,
                DashboardSection.Places,
                DashboardSection.Apps
            ]);
            var settingsService = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings
            {
                SelectedContactIds = new HashSet<Guid> { c1, c2 },
                ShowPhoneTile = true,
                ShowAppointmentsWidget = true,
                ShowListsSection = false,
                ShowPlacesSection = true,
                ShowGalleryWidget = false
            });

            var migration = new HomeWidgetMigrationService(
                repo,
                orderService,
                settingsService,
                NullLogger<HomeWidgetMigrationService>.Instance);

            await migration.EnsureMigratedAsync();

            var rows = await repo.GetAllAsync();
            Assert.Equal(7, rows.Count);
            Assert.Equal(HomeWidgetTypes.GamesContinue, rows[0].TypeKey);
            Assert.Equal(HomeWidgetTypes.AppointmentsUpcoming, rows[1].TypeKey);
            Assert.True(rows[1].IsVisible);

            Assert.Equal(HomeWidgetTypes.ContactsFavorites, rows[2].TypeKey);
            var favCfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(rows[2].ConfigJson);
            Assert.False(favCfg.ManualOrder);
            Assert.True(favCfg.ShowPhoneTile);
            Assert.Equal(2, favCfg.OrderedContactIds.Count);
            Assert.Contains(c1, favCfg.OrderedContactIds);
            Assert.Contains(c2, favCfg.OrderedContactIds);

            Assert.Equal(HomeWidgetTypes.GalleriesRotatingPhotos, rows[3].TypeKey);
            Assert.False(rows[3].IsVisible);

            Assert.Equal(HomeWidgetTypes.ListsOpen, rows[4].TypeKey);
            Assert.False(rows[4].IsVisible);

            Assert.Equal(HomeWidgetTypes.PlacesMyPlaces, rows[5].TypeKey);
            Assert.True(rows[5].IsVisible);

            Assert.Equal(HomeWidgetTypes.AppsQuickLaunch, rows[6].TypeKey);
            Assert.True(rows[6].IsVisible);

            // Second call is a no-op and preserves caregiver edits.
            await repo.DeleteAsync(rows[6].Id);
            await migration.EnsureMigratedAsync();
            Assert.Equal(6, (await repo.GetAllAsync()).Count);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Theory]
    [InlineData(CapabilityLevel.Independent, CapabilityLevel.Independent, CapabilityLevel.Independent)]
    [InlineData(CapabilityLevel.SomeSupport, CapabilityLevel.Independent, CapabilityLevel.SomeSupport)]
    [InlineData(CapabilityLevel.StrongSupport, CapabilityLevel.Independent, CapabilityLevel.StrongSupport)]
    [InlineData(CapabilityLevel.Independent, CapabilityLevel.StrongSupport, CapabilityLevel.StrongSupport)]
    public void DefaultLayouts_ResolveTierAndBuildExpectedWidgets(
        CapabilityLevel memory,
        CapabilityLevel phone,
        CapabilityLevel expectedTier)
    {
        var profile = new CapabilityProfile(Memory: memory, PhoneExperience: phone);
        Assert.Equal(expectedTier, HomeWidgetDefaultLayouts.ResolveTier(profile));

        var layout = HomeWidgetDefaultLayouts.CreateForProfile(profile);
        Assert.NotEmpty(layout);
        Assert.Contains(layout, w => w.TypeKey == HomeWidgetTypes.ContactsFavorites);
        // Today area stays fixed at top and is never a movable widget.
        Assert.DoesNotContain(layout, w => w.TypeKey.Contains("today", StringComparison.OrdinalIgnoreCase));
        if (expectedTier == CapabilityLevel.StrongSupport)
        {
            Assert.DoesNotContain(layout, w => w.TypeKey == HomeWidgetTypes.NewsHeadlines);
            Assert.DoesNotContain(layout, w => w.TypeKey == HomeWidgetTypes.GamesOverview);
        }
        else if (expectedTier == CapabilityLevel.Independent)
        {
            Assert.Contains(layout, w => w.TypeKey == HomeWidgetTypes.NewsHeadlines);
            Assert.Contains(layout, w => w.TypeKey == HomeWidgetTypes.GamesOverview);
        }
    }

    [Fact]
    public void RowLayout_PairsAdjacentSmallWidgetsOnNormalAndStacksOnLarge()
    {
        var items = new[]
        {
            new HomeWidgetInstance { TypeKey = "a", Size = HomeWidgetSize.Small },
            new HomeWidgetInstance { TypeKey = "b", Size = HomeWidgetSize.Small },
            new HomeWidgetInstance { TypeKey = "c", Size = HomeWidgetSize.Small },
            new HomeWidgetInstance { TypeKey = "d", Size = HomeWidgetSize.Wide },
            new HomeWidgetInstance { TypeKey = "e", Size = HomeWidgetSize.Small }
        };

        var normalRows = HomeWidgetRowLayout.Arrange(items, w => w.Size, TextScale.Normal);
        Assert.Equal(4, normalRows.Count);
        Assert.True(normalRows[0].IsPaired);
        Assert.Equal("a", normalRows[0].First.TypeKey);
        Assert.Equal("b", normalRows[0].Second!.TypeKey);
        Assert.False(normalRows[1].IsPaired); // lone small stretches full width
        Assert.Equal("c", normalRows[1].First.TypeKey);
        Assert.False(normalRows[2].IsPaired);
        Assert.False(normalRows[3].IsPaired);

        // On ExtraLarge text scale, small widgets never pair side-by-side.
        var xlRows = HomeWidgetRowLayout.Arrange(items, w => w.Size, TextScale.ExtraLarge);
        Assert.Equal(5, xlRows.Count);
        Assert.All(xlRows, r => Assert.False(r.IsPaired));
    }

    [Fact]
    public void ConfigSerializer_HandlesCorruptJsonGracefully()
    {
        var fallback = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>("{not-valid-json");
        Assert.False(fallback.ManualOrder);
        Assert.Empty(fallback.OrderedContactIds);

        var id = Guid.NewGuid();
        var json = HomeWidgetConfigSerializer.Serialize(new FavoritesWidgetConfig
        {
            ManualOrder = true,
            OrderedContactIds = [id],
            ShowPhoneTile = true
        });
        var roundTrip = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(json);
        Assert.True(roundTrip.ManualOrder);
        Assert.True(roundTrip.ShowPhoneTile);
        Assert.Single(roundTrip.OrderedContactIds, id);
    }

    private sealed class FakeSectionOrderService : IDashboardSectionOrderService
    {
        public FakeSectionOrderService(IReadOnlyList<DashboardSection> initial) => Current = initial;
        public IReadOnlyList<DashboardSection> Current { get; private set; }
        public bool IsCustom => !DashboardSectionOrder.IsDefault(Current);
        public event EventHandler<IReadOnlyList<DashboardSection>>? Changed;
        public void Save(IReadOnlyList<DashboardSection> order)
        {
            Current = order;
            Changed?.Invoke(this, Current);
        }
        public void Reset() => Save(DashboardSectionOrder.Default);
    }
}
