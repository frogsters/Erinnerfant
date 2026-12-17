using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Only favorites on the start page, with the one-time migration of an update (issue #119).</summary>
public sealed class Issue119FavoritesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);

    private readonly FakeDashboardWidgetSettingsService _widgets = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly ManualTimeProvider _time = new(Now);

    [Fact]
    public async Task AnUpdateWithoutChoice_TurnsTheFormerAutomaticChoiceIntoFavorites()
    {
        var contacts = Enumerable.Range(1, 8).Select(i => Contact($"K{i}"))
            .Append(Contact("Herz", ContactImportance.Heart))
            .Append(Contact("Weg", ContactImportance.Heart, isActive: false))
            .ToList();
        var favorites = Create(contacts);

        await favorites.EnsureMigratedAsync();

        var expected = StartPageContacts.SelectLegacyAutomatic(contacts).Select(c => c.Id).ToHashSet();
        Assert.Equal(StartPageContacts.LegacyAutomaticCount, favorites.FavoriteIds.Count);
        Assert.True(expected.SetEquals(favorites.FavoriteIds));
        Assert.Contains(contacts.Single(c => c.DisplayName == "Herz").Id, favorites.FavoriteIds);
        Assert.DoesNotContain(contacts.Single(c => c.DisplayName == "Weg").Id, favorites.FavoriteIds);
        Assert.True(_widgets.Current.ContactFavoritesMigrated);
    }

    [Fact]
    public async Task AnUpdateWithAManualChoice_KeepsExactlyThatChoice()
    {
        var anna = Contact("Anna");
        var ben = Contact("Ben", ContactImportance.Heart);
        _widgets.Save(new DashboardWidgetSettings { SelectedContactIds = new HashSet<Guid> { anna.Id } });
        var favorites = Create([anna, ben]);

        await favorites.EnsureMigratedAsync();

        Assert.Equal([anna.Id], favorites.FavoriteIds);
        Assert.True(_widgets.Current.ContactFavoritesMigrated);
    }

    [Fact]
    public async Task TheMigration_RunsOnlyOnce()
    {
        var contacts = new List<SocialContact> { Contact("Anna") };
        var favorites = Create(contacts);
        await favorites.EnsureMigratedAsync();
        favorites.SetFavorite(contacts[0].Id, false);

        contacts.Add(Contact("Ben", ContactImportance.Heart));
        await favorites.EnsureMigratedAsync();

        Assert.Empty(favorites.FavoriteIds);
    }

    [Fact]
    public async Task AFreshInstallation_StartsWithoutFavorites()
    {
        var favorites = Create([]);

        await favorites.EnsureMigratedAsync();

        Assert.Empty(favorites.FavoriteIds);
        Assert.True(_widgets.Current.ContactFavoritesMigrated);
    }

    [Fact]
    public void SetFavorite_AddsAndRemoves_AndSavesOnlyChanges()
    {
        var id = Guid.NewGuid();
        var favorites = Create([]);

        favorites.SetFavorite(id, true);
        favorites.SetFavorite(id, true);

        Assert.True(favorites.IsFavorite(id));
        Assert.Equal(1, _widgets.SaveCount);
        Assert.True(_widgets.Current.ContactFavoritesMigrated);

        favorites.SetFavorite(id, false);
        Assert.False(favorites.IsFavorite(id));
    }

    [Fact]
    public void TheStartPage_ShowsOnlyActiveFavorites_InTheirOrder()
    {
        var anna = Contact("Anna");
        var ben = Contact("Ben", ContactImportance.Heart);
        var old = Contact("Old", isActive: false);
        var carl = Contact("Carl", ContactImportance.Heart);

        var shown = StartPageContacts.SelectFavorites([anna, ben, old, carl], new HashSet<Guid> { anna.Id, ben.Id, old.Id });

        Assert.Equal(["Ben", "Anna"], shown.Select(c => c.DisplayName));
    }

    [Fact]
    public async Task TheStartPageSection_ShowsTheMigratedFavorites_AfterAnUpdate()
    {
        var contacts = new[] { Contact("Anna", ContactImportance.Heart), Contact("Ben") };
        var section = CreateSection(contacts);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Anna", "Ben"], section.Contacts.Select(c => c.Name));
    }

    [Fact]
    public async Task TheStartPageSection_StaysHidden_WithoutFavorites()
    {
        _widgets.Save(new DashboardWidgetSettings { ContactFavoritesMigrated = true });
        var section = CreateSection([Contact("Anna", ContactImportance.Heart)]);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Empty(section.Contacts);
        Assert.False(section.IsAvailable);
    }

    [Fact]
    public async Task TheStartPageSection_ShowsANewFavorite()
    {
        var anna = Contact("Anna");
        var ben = Contact("Ben");
        _widgets.Save(new DashboardWidgetSettings { ContactFavoritesMigrated = true, SelectedContactIds = new HashSet<Guid> { ben.Id } });
        var section = CreateSection([anna, ben]);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Ben"], section.Contacts.Select(c => c.Name));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void TheMigrationMark_IsStored(string? stored, bool expected)
    {
        var read = DashboardWidgetSettingsStorage.FromStoredValues(
            key => key == DashboardWidgetSettingsStorage.ContactFavoritesMigratedKey ? stored : null,
            NullLogger.Instance);

        Assert.Equal(expected, read.ContactFavoritesMigrated);
        Assert.Equal(
            SettingsValueParser.ToStoredValue(true),
            DashboardWidgetSettingsStorage.ToStoredValues(new DashboardWidgetSettings { ContactFavoritesMigrated = true })[DashboardWidgetSettingsStorage.ContactFavoritesMigratedKey]);
    }

    private ContactFavoritesService Create(IReadOnlyList<SocialContact> contacts) =>
        new(_widgets, new DashboardViewModelTests.StubContactService(contacts, "1"), NullLogger<ContactFavoritesService>.Instance);

    private DashboardContactsViewModel CreateSection(IReadOnlyList<SocialContact> contacts)
    {
        var service = new DashboardViewModelTests.StubContactService(contacts, "1");
        return new(
            service,
            new PassThroughContactCache(service),
            new ContactFavoritesService(_widgets, service, NullLogger<ContactFavoritesService>.Instance),
            _features,
            new FakePhoneCallLauncher(),
            new FakeNavigation(),
            new WidgetActionMenuViewModel(),
            _widgets,
            _time,
            new FakeSettingsService(),
            new InlineUiDispatcher(),
            NullLogger<DashboardContactsViewModel>.Instance);
    }

    private static SocialContact Contact(string name, ContactImportance importance = ContactImportance.Unmarked, bool isActive = true) =>
        new() { Id = Guid.NewGuid(), DisplayName = name, Importance = importance, IsActive = isActive };
}
