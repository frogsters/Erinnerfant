using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class FeatureFlagServiceTests : IAsyncLifetime
{
    private static readonly string[] AiFeatures =
    {
        FeatureNames.AiGenerateQuestions, FeatureNames.AiSimplifyText, FeatureNames.AiImproveSpeech, FeatureNames.AiOcr
    };

    private readonly TestDatabase _db = new();
    private readonly FakePackageEntitlementProvider _entitlements = new();
    private FeatureFlagService _service = null!;

    public async Task InitializeAsync()
    {
        _service = CreateService();
        await _service.InitializeAsync();
    }

    public async Task DisposeAsync()
    {
        _service.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Initialize_SeedsAllCatalogPackagesAndFeatures()
    {
        var packages = await _db.Features.GetPackagesAsync();

        Assert.Equal(
            new[] { FeaturePackageNames.Base, FeaturePackageNames.MemoryPlus, FeaturePackageNames.Family, FeaturePackageNames.AiHelper }.Order(),
            packages.Select(p => p.Name).Order());
        foreach (var definition in FeatureCatalog.Packages)
        {
            var package = packages.Single(p => p.Name == definition.Name);
            Assert.Equal(definition.Features.Order(), package.Features.Select(f => f.Name).Order());
            Assert.All(package.Features, f => Assert.Equal(package.Id, f.PackageId));
        }
    }

    [Theory]
    [InlineData(FeatureNames.DailyLog)]
    [InlineData(FeatureNames.Diary)]
    [InlineData(FeatureNames.Appointments)]
    [InlineData(FeatureNames.Lists)]
    [InlineData(FeatureNames.VoiceInput)]
    [InlineData(FeatureNames.ListDiaryEvents)]
    [InlineData(FeatureNames.DeviceCalendar)]
    [InlineData(FeatureNames.CallLog)]
    [InlineData(FeatureNames.Places)]
    [InlineData(FeatureNames.Contacts)]
    public void BaseMemoryPlusAndFamilyFeatures_AreEnabledByDefault(string feature)
    {
        Assert.True(_service.IsEnabled(feature));
    }

    [Fact]
    public void AiPackageAndAllAiFeatures_AreDisabledByDefault()
    {
        Assert.False(_service.IsPackageEnabled(FeaturePackageNames.AiHelper));
        Assert.All(AiFeatures, f => Assert.False(_service.IsEnabled(f)));
        Assert.True(_service.IsPackageEnabled(FeaturePackageNames.Base));
        Assert.True(_service.IsPackageEnabled(FeaturePackageNames.MemoryPlus));
        Assert.True(_service.IsPackageEnabled(FeaturePackageNames.Family));
    }

    [Fact]
    public void BeforeInitialization_CatalogDefaultsApply()
    {
        using var service = CreateService();

        Assert.True(service.IsEnabled(FeatureNames.Lists));
        Assert.False(service.IsEnabled(FeatureNames.AiOcr));
    }

    [Fact]
    public void UnknownFeature_IsDisabled()
    {
        Assert.False(_service.IsEnabled("DoesNotExist"));
        Assert.False(_service.IsPackageEnabled("DoesNotExist"));
    }

    [Fact]
    public async Task SetFeatureEnabled_SwitchesOnlyThatFeatureAndPersists()
    {
        await _service.SetFeatureEnabledAsync(FeatureNames.Lists, false);

        Assert.False(_service.IsEnabled(FeatureNames.Lists));
        Assert.True(_service.IsEnabled(FeatureNames.DailyLog));
        Assert.True(_service.IsPackageEnabled(FeaturePackageNames.Base));

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();
        Assert.False(reloaded.IsEnabled(FeatureNames.Lists));
    }

    [Fact]
    public async Task SetPackageEnabled_SwitchesAllItsFeatures()
    {
        await _service.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);

        Assert.True(_service.IsPackageEnabled(FeaturePackageNames.AiHelper));
        Assert.All(AiFeatures, f => Assert.True(_service.IsEnabled(f)));

        await _service.SetPackageEnabledAsync(FeaturePackageNames.MemoryPlus, false);

        Assert.False(_service.IsEnabled(FeatureNames.ListDiaryEvents));
        Assert.True(_service.IsEnabled(FeatureNames.Lists));
    }

    [Fact]
    public async Task StoredFlagOfTheRemovedRecall_IsIgnoredAndKept()
    {
        var memoryPlus = (await _db.Features.GetPackagesAsync()).Single(p => p.Name == FeaturePackageNames.MemoryPlus);
        var connection = await _db.Provider.GetConnectionAsync();
        await connection.InsertAsync(new FeatureFlag { Id = Guid.NewGuid(), Name = "Recall", IsEnabled = true, PackageId = memoryPlus.Id });

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        var package = reloaded.GetPackages().Single(p => p.Name == FeaturePackageNames.MemoryPlus);
        Assert.Equal(new[] { FeatureNames.ListDiaryEvents, FeatureNames.Games }, package.Features.Select(f => f.Name));
        Assert.False(reloaded.IsEnabled("Recall"));
        Assert.True(reloaded.IsEnabled(FeatureNames.ListDiaryEvents));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM FeatureFlag WHERE Name = 'Recall'"));
    }

    [Fact]
    public async Task FeatureOfADisabledPackage_IsDisabledEvenIfItsFlagIsOn()
    {
        await _service.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);
        await _service.SetFeatureEnabledAsync(FeatureNames.AiOcr, false);

        Assert.True(_service.IsEnabled(FeatureNames.AiSimplifyText));
        Assert.False(_service.IsEnabled(FeatureNames.AiOcr));

        var package = _service.GetPackages().Single(p => p.Name == FeaturePackageNames.AiHelper);
        Assert.True(package.IsEnabled);
        Assert.False(package.Features.Single(f => f.Name == FeatureNames.AiOcr).IsSwitchedOn);
    }

    [Fact]
    public async Task ChangesAreRaisedThroughFlagsChanged()
    {
        var raised = 0;
        _service.FlagsChanged += (_, _) => raised++;

        await _service.SetFeatureEnabledAsync(FeatureNames.ListDiaryEvents, false);
        await _service.SetFeatureEnabledAsync(FeatureNames.ListDiaryEvents, false);
        await _service.SetPackageEnabledAsync(FeaturePackageNames.AiHelper, true);

        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task UnknownNames_AreRejectedWhenSwitching()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.SetFeatureEnabledAsync("DoesNotExist", true));
        await Assert.ThrowsAsync<ArgumentException>(() => _service.SetPackageEnabledAsync("DoesNotExist", true));
    }

    [Fact]
    public void MissingEntitlement_DisablesThePackageAndRaisesFlagsChanged()
    {
        var raised = 0;
        _service.FlagsChanged += (_, _) => raised++;

        _entitlements.SetEntitled(FeaturePackageNames.Family, false);

        Assert.Equal(1, raised);
        Assert.False(_service.IsPackageEnabled(FeaturePackageNames.Family));
        Assert.False(_service.IsEnabled(FeatureNames.DeviceCalendar));
        var family = _service.GetPackages().Single(p => p.Name == FeaturePackageNames.Family);
        Assert.True(family.IsSwitchedOn);
        Assert.False(family.IsEntitled);
    }

    [Fact]
    public async Task Initialize_KeepsTheAdminsChoicesAndAddsNewCatalogFeatures()
    {
        await _service.SetFeatureEnabledAsync(FeatureNames.DailyLog, false);
        var db = await _db.Provider.GetConnectionAsync();
        await db.ExecuteAsync($"DELETE FROM {nameof(FeatureFlag)} WHERE Name = ?", FeatureNames.DeviceCalendar);

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        Assert.False(reloaded.IsEnabled(FeatureNames.DailyLog));
        Assert.True(reloaded.IsEnabled(FeatureNames.DeviceCalendar));
        Assert.Contains(
            (await _db.Features.GetPackagesAsync()).SelectMany(p => p.Features),
            f => f.Name == FeatureNames.DeviceCalendar);
    }

    [Fact]
    public async Task Initialize_AddsCallLogToADatabaseSeededBeforeIssue10()
    {
        var db = await _db.Provider.GetConnectionAsync();
        await db.ExecuteAsync($"DELETE FROM {nameof(FeatureFlag)} WHERE Name = ?", FeatureNames.CallLog);

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        Assert.True(reloaded.IsEnabled(FeatureNames.CallLog));
        var family = (await _db.Features.GetPackagesAsync()).Single(p => p.Name == FeaturePackageNames.Family);
        Assert.Contains(family.Features, f => f.Name == FeatureNames.CallLog && f.IsEnabled);
    }

    [Fact]
    public async Task Initialize_AddsPlacesEnabledToADatabaseSeededBeforeIssue14()
    {
        var db = await _db.Provider.GetConnectionAsync();
        await db.ExecuteAsync($"DELETE FROM {nameof(FeatureFlag)} WHERE Name = ?", FeatureNames.Places);

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        Assert.True(reloaded.IsEnabled(FeatureNames.Places));
        var family = (await _db.Features.GetPackagesAsync()).Single(p => p.Name == FeaturePackageNames.Family);
        Assert.Contains(family.Features, f => f.Name == FeatureNames.Places && f.IsEnabled);
    }

    [Fact]
    public async Task Initialize_AddsContactsEnabledToADatabaseSeededBeforeIssue18()
    {
        var db = await _db.Provider.GetConnectionAsync();
        await db.ExecuteAsync($"DELETE FROM {nameof(FeatureFlag)} WHERE Name = ?", FeatureNames.Contacts);

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        Assert.True(reloaded.IsEnabled(FeatureNames.Contacts));
        var family = (await _db.Features.GetPackagesAsync()).Single(p => p.Name == FeaturePackageNames.Family);
        Assert.Contains(family.Features, f => f.Name == FeatureNames.Contacts && f.IsEnabled);
    }

    [Fact]
    public async Task Initialize_AddsDiaryEnabledToADatabaseSeededBeforeIssue25()
    {
        var db = await _db.Provider.GetConnectionAsync();
        await db.ExecuteAsync($"DELETE FROM {nameof(FeatureFlag)} WHERE Name = ?", FeatureNames.Diary);

        using var reloaded = CreateService();
        await reloaded.InitializeAsync();

        Assert.True(reloaded.IsEnabled(FeatureNames.Diary));
        var basePackage = (await _db.Features.GetPackagesAsync()).Single(p => p.Name == FeaturePackageNames.Base);
        Assert.Contains(basePackage.Features, f => f.Name == FeatureNames.Diary && f.IsEnabled);
    }

    [Fact]
    public async Task Diary_CanBeSwitchedOffAndOnIndependently()
    {
        await _service.SetFeatureEnabledAsync(FeatureNames.Diary, false);

        Assert.False(_service.IsEnabled(FeatureNames.Diary));
        Assert.True(_service.IsEnabled(FeatureNames.DailyLog));

        await _service.SetFeatureEnabledAsync(FeatureNames.Diary, true);

        Assert.True(_service.IsEnabled(FeatureNames.Diary));
    }

    [Fact]
    public void Diary_BelongsToTheBasePackageAndKeepsItsStoredKey()
    {
        Assert.Equal(FeaturePackageNames.Base, FeatureCatalog.FindPackageOf(FeatureNames.Diary)?.Name);
        Assert.Equal("Diary", FeatureNames.Diary);
    }

    [Fact]
    public void Contacts_BelongsToTheFamilyPackage()
    {
        Assert.Equal(FeaturePackageNames.Family, FeatureCatalog.FindPackageOf(FeatureNames.Contacts)?.Name);
    }

    [Fact]
    public async Task Initialize_WithBrokenStorageOrLicenseCheck_KeepsDefaultsAndDoesNotThrow()
    {
        _entitlements.ThrowOnRefresh = true;
        using var service = new FeatureFlagService(new ThrowingRepository(), _entitlements, NullLogger<FeatureFlagService>.Instance);

        await service.InitializeAsync();

        Assert.True(service.IsEnabled(FeatureNames.Lists));
        Assert.False(service.IsEnabled(FeatureNames.AiOcr));
    }

    [Fact]
    public void Catalog_AssignsEveryFeatureToExactlyOnePackage()
    {
        var features = FeatureCatalog.Packages.SelectMany(p => p.Features).ToArray();

        Assert.Equal(features.Length, features.Distinct().Count());
        Assert.Equal(
            typeof(FeatureNames).GetFields().Select(f => (string)f.GetRawConstantValue()!).Order(),
            features.Order());
    }

    private FeatureFlagService CreateService() =>
        new(_db.Features, _entitlements, NullLogger<FeatureFlagService>.Instance);

    private sealed class ThrowingRepository : IFeatureFlagRepository
    {
        public Task<IReadOnlyList<FeaturePackage>> GetPackagesAsync() => throw new IOException("Disk full");

        public Task SaveAsync(IEnumerable<FeaturePackage> packages, IEnumerable<FeatureFlag> flags) => throw new IOException("Disk full");
    }
}
