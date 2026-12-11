using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class FeatureRoutesTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private FeatureFlagService _features = null!;

    public async Task InitializeAsync()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        await _features.InitializeAsync();
    }

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Theory]
    [InlineData(Routes.LogEvent, FeatureNames.DailyLog)]
    [InlineData(Routes.Diary, FeatureNames.Diary)]
    [InlineData(Routes.Appointments, FeatureNames.Appointments)]
    [InlineData(Routes.Lists, FeatureNames.Lists)]
    [InlineData(Routes.ListDetail, FeatureNames.Lists)]
    [InlineData(Routes.CreateList, FeatureNames.Lists)]
    [InlineData(Routes.CallLog, FeatureNames.CallLog)]
    [InlineData(Routes.CallNote, FeatureNames.CallLog)]
    [InlineData(Routes.Places, FeatureNames.Places)]
    [InlineData(Routes.PlaceEdit, FeatureNames.Places)]
    [InlineData(Routes.VehicleEdit, FeatureNames.Places)]
    [InlineData(Routes.Contacts, FeatureNames.Contacts)]
    [InlineData(Routes.ContactEdit, FeatureNames.Contacts)]
    [InlineData(Routes.EmergencySettings, FeatureNames.EmergencyHelp)]
    public void FeaturePages_RequireTheirFeature(string route, string feature)
    {
        Assert.Equal(feature, FeatureRoutes.GetRequiredFeature(route));
    }

    [Theory]
    [InlineData(Routes.Main)]
    [InlineData(Routes.Settings)]
    [InlineData(Routes.FeatureSettings)]
    [InlineData(Routes.PinEntry)]
    public void CorePages_AreAlwaysAvailable(string route)
    {
        Assert.Null(FeatureRoutes.GetRequiredFeature(route));
    }

    [Fact]
    public async Task DisabledFeature_BlocksItsPagesInAnySegment()
    {
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.Lists}/{Routes.ListDetail}?listId=1", _features));

        await _features.SetFeatureEnabledAsync(FeatureNames.Lists, false);

        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Lists}", _features));
        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Lists}/{Routes.ListDetail}?listId=1", _features));
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.Appointments}", _features));
        Assert.True(FeatureRoutes.IsAvailable(null, _features));
    }

    [Fact]
    public async Task DisabledContacts_BlocksTheContactPages()
    {
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.Contacts}/{Routes.ContactEdit}?contactId=1", _features));

        await _features.SetFeatureEnabledAsync(FeatureNames.Contacts, false);

        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Contacts}", _features));
        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Contacts}/{Routes.ContactEdit}?contactId=1", _features));
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.CallLog}", _features));
    }

    [Fact]
    public async Task DisabledDiary_BlocksTheDiaryPageButNeverTheStartPage()
    {
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.Diary}?day=2026-12-10", _features));

        await _features.SetFeatureEnabledAsync(FeatureNames.Diary, false);

        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Diary}", _features));
        Assert.False(FeatureRoutes.IsAvailable($"//{Routes.Diary}?day=2026-12-10", _features));
        Assert.True(FeatureRoutes.IsAvailable($"//{Routes.Main}", _features));
    }
}
