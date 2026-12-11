using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the optional home launcher of the kiosk mode (issue #30) in the Android manifest and activity.</summary>
public class KioskManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void LauncherAlias_IsDisabledByDefaultSoNormalInstallsSeeNoHomeAppPicker()
    {
        var alias = LauncherAlias();

        Assert.Equal("false", (string?)alias.Attribute(AndroidNs + "enabled"));
        Assert.Equal("true", (string?)alias.Attribute(AndroidNs + "exported"));
    }

    [Fact]
    public void LauncherAlias_IsAHomeAppTargetingTheMainActivity()
    {
        var alias = LauncherAlias();
        var filter = Assert.Single(alias.Elements("intent-filter"));
        var categories = filter.Elements("category").Select(c => (string?)c.Attribute(AndroidNs + "name"));

        Assert.Equal("android.intent.action.MAIN", (string?)filter.Element("action")!.Attribute(AndroidNs + "name"));
        Assert.Equal(new[] { "android.intent.category.HOME", "android.intent.category.DEFAULT" }, categories);
        Assert.Contains($"Name = \"{(string?)alias.Attribute(AndroidNs + "targetActivity")}\"", MainActivity(), StringComparison.Ordinal);
    }

    [Fact]
    public void LauncherAlias_NameMatchesThePlatformService()
    {
        var platform = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "AndroidKioskPlatform.cs"));

        Assert.Contains($"LauncherAliasName = \"{(string?)LauncherAlias().Attribute(AndroidNs + "name")}\"", platform, StringComparison.Ordinal);
    }

    [Fact]
    public void MainActivity_IsASingleTaskSoTheHomeButtonReusesIt()
    {
        var activity = MainActivity();

        Assert.Contains("LaunchMode = LaunchMode.SingleTask", activity, StringComparison.Ordinal);
        Assert.Contains("GetService<IKioskService>()?.OnAppResumed()", activity, StringComparison.Ordinal);
    }

    [Fact]
    public void KioskServices_AreRegisteredOnceAndPlatformServicesForAndroidAndOtherPlatforms()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Equal(2, Regex.Matches(program, @"AddSingleton<IKioskPlatform,").Count);
        Assert.Single(Regex.Matches(program, @"AddSingleton<IKioskService, KioskService>"));
    }

    [Theory]
    [InlineData("KioskService.cs", "KioskService")]
    [InlineData("AndroidEmergencyDialer.cs", "AndroidEmergencyDialer")]
    public void KioskServices_OnlyDependOnInterfaces(string file, string type)
    {
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", file));
        var parameters = Regex.Match(source, $@"public {type}\((?<parameters>[^)]*)\)").Groups["parameters"].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(parameter => parameter[..parameter.LastIndexOf(' ')].Trim());

        Assert.All(parameters, parameter => Assert.Matches(@"^I[A-Z]\w*(<\w+>)?$", parameter));
    }

    private static XElement LauncherAlias() =>
        Assert.Single(XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!
            .Element("application")!.Elements("activity-alias"));

    private static string MainActivity() =>
        File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MainActivity.cs"));
}
