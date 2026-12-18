using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers the 7-step caregiver setup assistant, pure CapabilityProfileMapper, persistence,
/// skip logic, standalone capability reassessment and XAML guards (issue #129).
/// </summary>
public sealed class Issue129SetupAssistantTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeNavigation _navigation = new();
    private readonly InMemoryCapabilityProfileStore _profileStore = new();
    private readonly InMemoryEmergencySettingsStore _emergencyStore = new();
    private readonly RecordingSecurityService _security = new();
    private readonly RecordingEmailLauncher _email = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public void Mapper_MapsAllFiveAreasToExistingAppSettings()
    {
        var mapper = new CapabilityProfileMapper();

        var independent = mapper.Apply(
            new AppSettings(),
            new CapabilityProfile(
                Vision: CapabilityLevel.Independent,
                Hearing: CapabilityLevel.Independent,
                Dexterity: CapabilityLevel.Independent,
                Memory: CapabilityLevel.Independent,
                PhoneExperience: CapabilityLevel.Independent));

        Assert.Equal(TextScale.Normal, independent.TextScale);
        Assert.Equal(ContrastMode.System, independent.Contrast);
        Assert.False(independent.AutoReadGameInstructions);
        Assert.False(independent.MuteCardTones);
        Assert.Equal(AppOpenGreeting.Chime, independent.AppOpenGreeting);
        Assert.False(independent.SimpleView);
        Assert.Equal(3, independent.CheckInsPerDay);
        Assert.Equal(HelpButtonStyle.Compact, independent.HelpButtonStyle);
        Assert.Equal(InteractionMode.Both, independent.InteractionMode);
        Assert.True(independent.ShowTamagotchi);

        var supported = mapper.Apply(
            new AppSettings(),
            new CapabilityProfile(
                Vision: CapabilityLevel.StrongSupport,
                Hearing: CapabilityLevel.SomeSupport,
                Dexterity: CapabilityLevel.SomeSupport,
                Memory: CapabilityLevel.StrongSupport,
                PhoneExperience: CapabilityLevel.StrongSupport));

        Assert.Equal(TextScale.ExtraLarge, supported.TextScale);
        Assert.Equal(ContrastMode.High, supported.Contrast);
        Assert.True(supported.AutoReadGameInstructions);
        Assert.True(supported.SimpleView);
        Assert.Equal(5, supported.CheckInsPerDay);
        Assert.Equal(HelpButtonStyle.Prominent, supported.HelpButtonStyle);
        Assert.Equal(InteractionMode.ButtonOnly, supported.InteractionMode);
        Assert.Equal(PlaceAddPermission.Blocked, supported.PlaceAddPermission);
        Assert.False(supported.ShowTamagotchi);

        // Hearing StrongSupport prefers reading and gentle haptics without tones.
        var quiet = mapper.Apply(new AppSettings(), new CapabilityProfile(Hearing: CapabilityLevel.StrongSupport));
        Assert.False(quiet.AutoReadGameInstructions);
        Assert.True(quiet.MuteCardTones);
        Assert.Equal(AppOpenGreeting.Off, quiet.AppOpenGreeting);
        Assert.True(quiet.GentleHaptics);

        // Dexterity StrongSupport enlarges touch targets even when Vision is Independent.
        var motor = mapper.Apply(new AppSettings(), new CapabilityProfile(Vision: CapabilityLevel.Independent, Dexterity: CapabilityLevel.StrongSupport));
        Assert.Equal(TextScale.ExtraLarge, motor.TextScale);
        Assert.Equal(InteractionMode.ButtonOnly, motor.InteractionMode);
    }

    [Fact]
    public void Mapper_SuggestsHomeScreenModeBasedOnMemoryAndPhoneExperience()
    {
        var mapper = new CapabilityProfileMapper();

        Assert.Equal(HomeScreenMode.LauncherAndKiosk, mapper.SuggestHomeScreenMode(new CapabilityProfile(Memory: CapabilityLevel.StrongSupport)));
        Assert.Equal(HomeScreenMode.Launcher, mapper.SuggestHomeScreenMode(new CapabilityProfile(Memory: CapabilityLevel.SomeSupport, PhoneExperience: CapabilityLevel.StrongSupport)));
        Assert.Equal(HomeScreenMode.None, mapper.SuggestHomeScreenMode(new CapabilityProfile(Memory: CapabilityLevel.Independent, PhoneExperience: CapabilityLevel.Independent)));
    }

    [Fact]
    public void Storage_RoundTripsAndFallsBackGracefullyForExistingInstalls()
    {
        var empty = new Dictionary<string, string?>();
        Assert.False(CapabilityProfileStorage.IsSaved(k => empty.GetValueOrDefault(k)));
        Assert.Equal(new CapabilityProfile(), CapabilityProfileStorage.FromStoredValues(k => empty.GetValueOrDefault(k)));

        var profile = new CapabilityProfile(CapabilityLevel.StrongSupport, CapabilityLevel.SomeSupport, CapabilityLevel.StrongSupport, CapabilityLevel.Independent, CapabilityLevel.SomeSupport);
        var stored = CapabilityProfileStorage.ToStoredValues(profile).ToDictionary(kv => kv.Key, kv => (string?)kv.Value);
        Assert.True(CapabilityProfileStorage.IsSaved(k => stored.GetValueOrDefault(k)));
        Assert.Equal(profile, CapabilityProfileStorage.FromStoredValues(k => stored.GetValueOrDefault(k)));
    }

    [Fact]
    public async Task WelcomeStep_SendFeedbackOpensMailtoAndHandlesMissingMailApp()
    {
        var setup = CreateSetup();
        _email.ReturnValue = true;

        await setup.SendFeedbackCommand.ExecuteAsync(null);
        Assert.Equal(AppLinks.FeedbackEmail, _email.LastRecipient);
        Assert.False(setup.HasFeedbackStatus);

        _email.ReturnValue = false;
        await setup.SendFeedbackCommand.ExecuteAsync(null);
        Assert.True(setup.HasFeedbackStatus);
    }

    [Fact]
    public async Task OptionalSteps_CanBeSkippedWithoutStoringEmergencyOrPin()
    {
        var setup = CreateSetup();
        await AdvanceToStep5Async(setup);
        Assert.True(setup.IsEmergencyStep);
        Assert.True(setup.CanSkipStep);

        setup.EmergencyContactName = "Anna";
        setup.EmergencyPhoneNumber = "+43664111222";
        setup.SkipStepCommand.Execute(null);

        Assert.True(setup.IsAdminPinStep);
        Assert.True(setup.CanSkipStep);
        setup.AdminPin = "1234";
        setup.AdminPinConfirm = "1234";
        setup.SkipStepCommand.Execute(null);

        Assert.True(setup.IsPermissionsStep);
        Assert.False(setup.CanSkipStep);
        await setup.NextCommand.ExecuteAsync(null);

        Assert.Equal(0, _emergencyStore.SaveCalls);
        Assert.Null(_security.LastSetAdminPin);
        Assert.True(_profileStore.HasSavedProfile);
        Assert.Equal(Routes.Main, Assert.Single(_navigation.Visited));
    }

    [Fact]
    public async Task EmergencyContactAndAdminPin_ValidateAndPersistOnFinish()
    {
        var setup = CreateSetup();
        await AdvanceToStep5Async(setup);

        setup.EmergencyContactName = "Tochter Anna";
        setup.EmergencyPhoneNumber = "+43 664 1234567";
        setup.EmergencyAutoCall = true;
        await setup.NextCommand.ExecuteAsync(null); // 5 -> 6

        // Invalid PIN length stays on step 6.
        setup.AdminPin = "12";
        setup.AdminPinConfirm = "12";
        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsAdminPinStep);
        Assert.True(setup.HasPinError);

        // Mismatched PIN stays on step 6.
        setup.AdminPin = "2580";
        setup.AdminPinConfirm = "2581";
        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsAdminPinStep);
        Assert.True(setup.HasPinError);

        // Valid matching PIN advances to step 7 and persists on OpenPermissionsCommand.
        setup.AdminPin = "2580";
        setup.AdminPinConfirm = "2580";
        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsPermissionsStep);

        await setup.OpenPermissionsCommand.ExecuteAsync(null);
        Assert.Equal("Tochter Anna", _emergencyStore.Stored.EmergencyContactName);
        Assert.Equal("+43 664 1234567", _emergencyStore.Stored.EmergencyPhoneNumber);
        Assert.True(_emergencyStore.Stored.IsAutoCallEnabled);
        Assert.Equal("2580", _security.LastSetAdminPin);
        Assert.Equal(Routes.PermissionsSettings, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public async Task StandaloneCapabilityReassessment_SavesAndReturnsWithoutFullWizard()
    {
        var setup = CreateSetup();
        setup.OpenCapabilitiesOnly();

        Assert.True(setup.IsCapabilityOnlyMode);
        Assert.True(setup.IsCapabilitiesStep);
        Assert.False(setup.ShowsProgress);
        Assert.False(setup.CanGoBack);

        setup.CapabilityAreas[0].Select(CapabilityLevel.StrongSupport);
        Assert.True(setup.PreviewIsHighContrast);

        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        Assert.Equal(CapabilityLevel.StrongSupport, _profileStore.Current.Vision);
        Assert.Equal(ContrastMode.High, _settings.Current.Contrast);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task ExistingInstallation_IsNeverForcedThroughSetupAgain()
    {
        await _db.People.SavePersonAsync(new Person
        {
            Id = Guid.NewGuid(),
            Name = "Opa Franz",
            BirthDate = new DateTime(1942, 5, 10),
            IsPrimaryUser = true
        });

        var requirement = new SetupRequirementService(_db.People, _time);
        Assert.False(await requirement.ShouldOfferSetupAsync());
    }

    [Fact]
    public void SetupPage_RespectsXamlGuards_AndUsesEliInsteadOfHugo()
    {
        var doc = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/SetupPage.xaml"));
        var descendants = doc.Descendants().ToList();

        Assert.DoesNotContain(descendants, e => e.Name.LocalName == "FlexLayout");
        Assert.Contains(descendants, e => e.Name.LocalName == "ElephantMascotView");

        foreach (var grid in descendants.Where(e => e.Name.LocalName == "Grid"))
        {
            foreach (var child in grid.Elements())
            {
                Assert.False(
                    child.Attribute("BindingContext") is not null && child.Attribute("IsVisible") is not null,
                    $"Grid child {child.Name.LocalName} in SetupPage.xaml must not set both BindingContext and IsVisible.");
            }
        }

        Assert.Contains("Eli", AppResources.SetupWelcomeEliDescription, StringComparison.Ordinal);
        Assert.Contains("Eli", AppResources.SetupPersonalIntro, StringComparison.Ordinal);
        Assert.DoesNotContain("Hugo", AppResources.SetupWelcomeEliDescription, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Hugo", AppResources.SetupPersonalIntro, StringComparison.OrdinalIgnoreCase);
    }

    private async Task AdvanceToStep5Async(SetupViewModel setup)
    {
        await setup.NextCommand.ExecuteAsync(null); // 1 -> 2
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(1948, 3, 1);
        await setup.NextCommand.ExecuteAsync(null); // 2 -> 3
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null); // 3 -> 4
        await setup.NextCommand.ExecuteAsync(null); // 4 -> 5
    }

    private SetupViewModel CreateSetup() => new(
        _db.People,
        _settings,
        _kiosk,
        _navigation,
        _time,
        NullLogger<SetupViewModel>.Instance,
        new CapabilityProfileMapper(),
        _profileStore,
        _emergencyStore,
        _security,
        _email);

    private sealed class InMemoryCapabilityProfileStore : ICapabilityProfileStore
    {
        public CapabilityProfile Current { get; private set; } = new();
        public bool HasSavedProfile { get; private set; }
        public void Save(CapabilityProfile profile)
        {
            Current = profile;
            HasSavedProfile = true;
        }
    }

    private sealed class InMemoryEmergencySettingsStore : IEmergencySettingsStore
    {
        public EmergencySettings Stored { get; private set; } = new();
        public int SaveCalls { get; private set; }
        public Task<EmergencySettings> GetAsync() => Task.FromResult(Stored);
        public Task SaveAsync(EmergencySettings settings)
        {
            Stored = settings;
            SaveCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingSecurityService : ISecurityService
    {
        public string? LastSetAdminPin { get; private set; }
        public Task<bool> HasPinAsync(PinKind kind) => Task.FromResult(LastSetAdminPin is not null);
        public Task<PinChangeResult> SetPinAsync(PinKind kind, string pin)
        {
            if (kind == PinKind.Admin)
            {
                LastSetAdminPin = pin;
            }

            return Task.FromResult(PinChangeResult.Saved);
        }

        public Task RemoveUserPinAsync() => Task.CompletedTask;
        public Task<PinVerificationResult> VerifyPinAsync(PinKind kind, string pin) => Task.FromResult(new PinVerificationResult(PinVerificationStatus.Success));
        public Task<TimeSpan> GetLockoutRemainingAsync(PinKind kind) => Task.FromResult(TimeSpan.Zero);
        public Task<bool> IsBiometricUnlockEnabledAsync() => Task.FromResult(false);
        public Task<BiometricSetupResult> SetBiometricUnlockEnabledAsync(bool enabled) => Task.FromResult(BiometricSetupResult.Enabled);
    }

    private sealed class RecordingEmailLauncher : IEmailLauncher
    {
        public bool ReturnValue { get; set; } = true;
        public string? LastRecipient { get; private set; }
        public Task<bool> ComposeAsync(string recipient, string subject, string? body = null)
        {
            LastRecipient = recipient;
            return Task.FromResult(ReturnValue);
        }
    }
}
