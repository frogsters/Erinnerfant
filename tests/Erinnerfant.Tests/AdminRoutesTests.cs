using Erinnerfant.Services;
using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

public sealed class AdminRoutesTests
{
    [Theory]
    [InlineData("//SettingsPage")]
    [InlineData("//SetupPage")]
    [InlineData("//SecuritySettingsPage")]
    [InlineData("//SecuritySettingsPage/PersonEditPage?personId=42")]
    [InlineData("PersonEditPage")]
    [InlineData("SettingsPage")]
    [InlineData("//FeatureSettingsPage")]
    [InlineData("//PlacesPage")]
    [InlineData("//PlacesPage/PlaceEditPage?placeId=42")]
    [InlineData("//PlacesPage/VehicleEditPage?vehicleId=42")]
    [InlineData("//ContactsPage")]
    [InlineData("//ContactsPage/ContactEditPage?contactId=42")]
    [InlineData("//SecuritySettingsPage/EmergencySettingsPage")]
    public void AdminLocations_RequireAdmin(string location)
    {
        Assert.True(AdminRoutes.RequiresAdmin(location));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("//MainPage")]
    [InlineData("//LogEventPage")]
    [InlineData("//AppointmentPage")]
    [InlineData("//ListsPage/ListDetailPage?listId=1")]
    [InlineData("//MainPage/PinEntryPage")]
    [InlineData("//ListsPage?from=SettingsPage")]
    public void DailyLocations_StayOpen(string? location)
    {
        Assert.False(AdminRoutes.RequiresAdmin(location));
    }

    [Fact]
    public void CoreRoutes_AreNeverAdminRoutes()
    {
        var core = new[] { Routes.Main, Routes.LogEvent, Routes.Appointments, Routes.Lists, Routes.ListDetail, Routes.CreateList, Routes.PinEntry };

        Assert.DoesNotContain(core, AdminRoutes.Contains);
    }
}
