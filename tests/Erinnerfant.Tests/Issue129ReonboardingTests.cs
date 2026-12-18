using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers the one-time re-run of the 7-step setup assistant after an update for installations that were already set up
/// (issue #129): the decision, the prefill and keeping the previous settings.
/// </summary>
public sealed class Issue129ReonboardingTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeNavigation _navigation = new();
    private readonly MemoryReonboardingStore _marker = new();
    private readonly MemoryProfileStore _profiles = new();
    private readonly MemoryEmergencyStore _emergency = new();
    private readonly PinSecurity _security = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Theory]
    [InlineData(true, 0, SetupOffer.FirstSetup)]
    [InlineData(true, 1, SetupOffer.FirstSetup)]
    [InlineData(false, 0, SetupOffer.Reonboarding)]
    [InlineData(false, 1, SetupOffer.None)]
    [InlineData(false, 2, SetupOffer.None)]
    public void Decision_OffersFirstSetupOrTheOneTimeRerunOnlyWhenNeeded(bool incomplete, int version, SetupOffer expected) =>
        Assert.Equal(expected, SetupRequirementService.Decide(incomplete, version));

    [Fact]
    public async Task ExistingInstallation_IsOfferedTheRerunOncePerRun_UntilTheMarkerIsSet()
    {
        await SavePrimaryPersonAsync();
        var requirement = new SetupRequirementService(_db.People, _time, _marker);

        Assert.Equal(SetupOffer.Reonboarding, await requirement.GetOfferAsync());
        Assert.Equal(SetupOffer.None, await requirement.GetOfferAsync());

        _marker.MarkCompleted();
        var nextRun = new SetupRequirementService(_db.People, _time, _marker);
        Assert.Equal(SetupOffer.None, await nextRun.GetOfferAsync());
    }

    [Fact]
    public async Task FreshInstallation_GetsTheNormalFirstSetup()
    {
        var requirement = new SetupRequirementService(_db.People, _time, _marker);
        Assert.Equal(SetupOffer.FirstSetup, await requirement.GetOfferAsync());
    }

    [Fact]
    public void Marker_NeverGoesBackwards()
    {
        _marker.MarkCompleted();
        _marker.MarkCompleted();
        Assert.Equal(ISetupReonboardingStore.CurrentVersion, _marker.CompletedVersion);
    }

    [Fact]
    public void DeriveFrom_EstimatesSupportFromTheCurrentSettings()
    {
        var mapper = new CapabilityProfileMapper();
        var derived = mapper.DeriveFrom(new AppSettings(
            Contrast: ContrastMode.High,
            TextScale: TextScale.ExtraLarge,
            MuteCardTones: true,
            SimpleView: true,
            CheckInsPerDay: 5,
            InteractionMode: InteractionMode.ButtonOnly,
            PlaceAddPermission: PlaceAddPermission.Blocked));

        Assert.Equal(new CapabilityProfile(CapabilityLevel.StrongSupport, CapabilityLevel.StrongSupport, CapabilityLevel.StrongSupport, CapabilityLevel.StrongSupport, CapabilityLevel.StrongSupport), derived);

        var plain = mapper.DeriveFrom(new AppSettings(HelpButtonStyle: HelpButtonStyle.Compact, InteractionMode: InteractionMode.Both, CheckInsPerDay: 3));
        Assert.Equal(new CapabilityProfile(CapabilityLevel.Independent, CapabilityLevel.Independent, CapabilityLevel.Independent, CapabilityLevel.Independent, CapabilityLevel.Independent), plain);
    }

    [Fact]
    public async Task Rerun_IsPrefilledWithNameBirthDateHomeScreenEmergencyContactAndPinState()
    {
        await SavePrimaryPersonAsync();
        _settings.Save(new AppSettings(EnableHomeLauncher: true, StartInKioskMode: true, TextScale: TextScale.Large));
        _emergency.Stored = new EmergencySettings { EmergencyContactName = "Tochter Anna", EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true };
        _security.HasAdminPin = true;

        var setup = CreateSetup();
        setup.OpenReonboarding();
        await setup.LoadCommand.ExecuteAsync(null);

        Assert.True(setup.IsReonboardingMode);
        Assert.Equal("Maria", setup.UserName);
        Assert.Equal(new DateTime(1948, 3, 1), setup.BirthDate);
        Assert.True(setup.IsBirthDateChosen);
        Assert.Equal(HomeScreenMode.LauncherAndKiosk, setup.HomeScreenMode);
        Assert.Equal("Tochter Anna", setup.EmergencyContactName);
        Assert.Equal("+436641234567", setup.EmergencyPhoneNumber);
        Assert.True(setup.EmergencyAutoCall);
        Assert.True(setup.HasExistingAdminPin);
        Assert.True(setup.KeepsExistingAdminPin);
        Assert.False(setup.ShowsAdminPinEntry);
        Assert.Equal(CapabilityLevel.SomeSupport, setup.CapabilityProfile.Vision);
    }

    [Fact]
    public async Task KeepPreviousSettings_ChangesNothingAndSetsTheMarker()
    {
        await SavePrimaryPersonAsync();
        var before = new AppSettings(TextScale: TextScale.Large, EnableHomeLauncher: true);
        _settings.Save(before);

        var setup = CreateSetup();
        setup.OpenReonboarding();
        await setup.LoadCommand.ExecuteAsync(null);
        await setup.KeepPreviousSettingsCommand.ExecuteAsync(null);

        Assert.Equal(before, _settings.Current);
        Assert.False(_profiles.HasSavedProfile);
        Assert.Equal("Maria", (await _db.People.GetPrimaryPersonAsync())!.Name);
        Assert.Equal(ISetupReonboardingStore.CurrentVersion, _marker.CompletedVersion);
        Assert.Equal(Routes.Main, Assert.Single(_navigation.Visited));
    }

    [Fact]
    public async Task FinishingTheRerunWithoutChangingTheAssessment_KeepsDisplaySettingsAndSetsTheMarker()
    {
        await SavePrimaryPersonAsync();
        var before = new AppSettings(TextScale: TextScale.Small, DailyCheckIns: false, MorningRoutine: false, HelpButtonStyle: HelpButtonStyle.Hidden);
        _settings.Save(before);

        var setup = CreateSetup();
        setup.OpenReonboarding();
        await setup.LoadCommand.ExecuteAsync(null);
        for (var i = 0; i < SetupViewModel.StepCount; i++)
        {
            await setup.NextCommand.ExecuteAsync(null);
        }

        Assert.Equal(before, _settings.Current);
        Assert.Equal(ISetupReonboardingStore.CurrentVersion, _marker.CompletedVersion);
        Assert.Contains(Routes.Main, _navigation.Visited);
    }

    [Fact]
    public async Task FinishingTheFirstSetup_SetsTheMarkerSoFreshInstallsAreNotAskedAgain()
    {
        var setup = CreateSetup();
        await setup.LoadCommand.ExecuteAsync(null);
        await setup.NextCommand.ExecuteAsync(null);
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(1948, 3, 1);
        for (var i = 0; i < SetupViewModel.StepCount - 1; i++)
        {
            await setup.NextCommand.ExecuteAsync(null);
        }

        Assert.Equal(ISetupReonboardingStore.CurrentVersion, _marker.CompletedVersion);
        Assert.Equal(SetupOffer.None, SetupRequirementService.Decide(false, _marker.CompletedVersion));
    }

    private async Task SavePrimaryPersonAsync() =>
        await _db.People.SavePersonAsync(new Person
        {
            Id = Guid.NewGuid(),
            Name = "Maria",
            BirthDate = new DateTime(1948, 3, 1),
            IsPrimaryUser = true,
        });

    private SetupViewModel CreateSetup() => new(
        _db.People,
        _settings,
        _kiosk,
        _navigation,
        _time,
        NullLogger<SetupViewModel>.Instance,
        new CapabilityProfileMapper(),
        _profiles,
        _emergency,
        _security,
        null,
        _marker);

    private sealed class MemoryReonboardingStore : ISetupReonboardingStore
    {
        public int CompletedVersion { get; private set; }

        public void MarkCompleted() => CompletedVersion = Math.Max(CompletedVersion, ISetupReonboardingStore.CurrentVersion);
    }

    private sealed class MemoryProfileStore : ICapabilityProfileStore
    {
        public CapabilityProfile Current { get; private set; } = new();

        public bool HasSavedProfile { get; private set; }

        public void Save(CapabilityProfile profile)
        {
            Current = profile;
            HasSavedProfile = true;
        }
    }

    private sealed class MemoryEmergencyStore : IEmergencySettingsStore
    {
        public EmergencySettings Stored { get; set; } = new();

        public Task<EmergencySettings> GetAsync() => Task.FromResult(Stored);

        public Task SaveAsync(EmergencySettings settings)
        {
            Stored = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class PinSecurity : ISecurityService
    {
        public bool HasAdminPin { get; set; }

        public Task<bool> HasPinAsync(PinKind kind) => Task.FromResult(kind == PinKind.Admin && HasAdminPin);

        public Task<PinChangeResult> SetPinAsync(PinKind kind, string pin) => Task.FromResult(PinChangeResult.Saved);

        public Task RemoveUserPinAsync() => Task.CompletedTask;

        public Task<PinVerificationResult> VerifyPinAsync(PinKind kind, string pin) => Task.FromResult(new PinVerificationResult(PinVerificationStatus.Success));

        public Task<TimeSpan> GetLockoutRemainingAsync(PinKind kind) => Task.FromResult(TimeSpan.Zero);

        public Task<bool> IsBiometricUnlockEnabledAsync() => Task.FromResult(false);

        public Task<BiometricSetupResult> SetBiometricUnlockEnabledAsync(bool enabled) => Task.FromResult(BiometricSetupResult.Enabled);
    }
}
