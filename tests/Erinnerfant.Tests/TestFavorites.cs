using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Favorites for tests that do not care about the one-time migration of issue #119.</summary>
internal static class TestFavorites
{
    /// <summary>Gets favorites on <paramref name="widgets"/> whose migration finds no stored contacts, so it changes nothing.</summary>
    public static ContactFavoritesService WithoutStoredContacts(IDashboardWidgetSettingsService widgets) =>
        new(widgets, new DashboardViewModelTests.StubContactService([], null), NullLogger<ContactFavoritesService>.Instance);
}
