using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Guards the four display packages and the home screen modes of the setup assistant (issue #117).</summary>
public class SetupPresetsTests
{
    [Theory]
    [InlineData(DisplayPackage.StillFit, TextScale.Small, false, InteractionMode.Both)]
    [InlineData(DisplayPackage.LightlySupported, TextScale.Normal, false, InteractionMode.Both)]
    [InlineData(DisplayPackage.ClearlySupported, TextScale.Large, true, InteractionMode.ButtonOnly)]
    [InlineData(DisplayPackage.StronglySupported, TextScale.ExtraLarge, true, InteractionMode.ButtonOnly)]
    public void Package_SetsTextSizeViewAndInteraction(DisplayPackage package, TextScale scale, bool simple, InteractionMode interaction)
    {
        var settings = SetupPresets.ApplyPackage(new AppSettings(HelpButtonStyle: HelpButtonStyle.Hidden), package);

        Assert.Equal(scale, settings.TextScale);
        Assert.Equal(simple, settings.SimpleView);
        Assert.Equal(interaction, settings.InteractionMode);
        Assert.Equal(HelpButtonStyle.Prominent, settings.HelpButtonStyle);
    }

    [Fact]
    public void NoPackage_UsesTheExtraSmallText()
    {
        var scales = SetupPresets.Packages.Select(p => SetupPresets.ApplyPackage(new AppSettings(), p).TextScale);

        Assert.DoesNotContain(TextScale.ExtraSmall, scales);
    }

    [Fact]
    public void OnlyTheStrongPackage_ForcesHighContrast()
    {
        var high = new AppSettings(Contrast: ContrastMode.High);

        Assert.Equal(ContrastMode.High, SetupPresets.ApplyPackage(new AppSettings(), DisplayPackage.StronglySupported).Contrast);
        Assert.Equal(ContrastMode.System, SetupPresets.ApplyPackage(high, DisplayPackage.ClearlySupported).Contrast);
        Assert.Equal(ContrastMode.Normal, SetupPresets.ApplyPackage(new AppSettings(Contrast: ContrastMode.Normal), DisplayPackage.StillFit).Contrast);
    }

    [Fact]
    public void NormalPackages_ShowTheElephant()
    {
        var settings = SetupPresets.ApplyPackage(new AppSettings(ShowTamagotchi: false), DisplayPackage.StillFit);

        Assert.True(settings.ShowTamagotchi);
    }

    [Fact]
    public void Package_KeepsValuesItDoesNotMention()
    {
        var settings = SetupPresets.ApplyPackage(new AppSettings(Theme: ThemeMode.Dark, DemoMode: true), DisplayPackage.ClearlySupported);

        Assert.Equal(ThemeMode.Dark, settings.Theme);
        Assert.True(settings.DemoMode);
    }

    [Fact]
    public void TheDefaults_MatchTheLightlySupportedPackage() =>
        Assert.Equal(DisplayPackage.LightlySupported, SetupPresets.MatchPackage(new AppSettings()));

    [Fact]
    public void EveryPackage_IsRecognizedAgain()
    {
        foreach (var package in SetupPresets.Packages)
        {
            Assert.Equal(package, SetupPresets.MatchPackage(SetupPresets.ApplyPackage(new AppSettings(), package)));
        }
    }

    [Fact]
    public void FineTunedSettings_MatchNoPackage()
    {
        var tuned = SetupPresets.ApplyPackage(new AppSettings(), DisplayPackage.ClearlySupported) with { TextScale = TextScale.Small };

        Assert.Null(SetupPresets.MatchPackage(tuned));
    }

    [Theory]
    [InlineData(HomeScreenMode.None, false, false)]
    [InlineData(HomeScreenMode.Launcher, true, false)]
    [InlineData(HomeScreenMode.Kiosk, false, true)]
    [InlineData(HomeScreenMode.LauncherAndKiosk, true, true)]
    public void HomeScreenMode_SetsLauncherAndKiosk(HomeScreenMode mode, bool launcher, bool kiosk)
    {
        var settings = SetupPresets.ApplyHomeScreenMode(new AppSettings(), mode);

        Assert.Equal(launcher, settings.EnableHomeLauncher);
        Assert.Equal(kiosk, settings.StartInKioskMode);
        Assert.Equal(mode, SetupPresets.HomeScreenModeOf(settings));
    }
}
