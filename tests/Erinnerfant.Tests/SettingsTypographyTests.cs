using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public class SettingsTypographyTests
{
    private const string SettingsSizesElement = "SettingsSizes";

    public static TheoryData<string> SettingsPages => new(AdminRoutes.All);

    public static TheoryData<string> AppPages => new(
        Directory.GetFiles(EdgeToEdgeConfigurationTests.MarkupPath("Views"), "*.xaml")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(page => !AdminRoutes.Contains(page!))
            .Select(page => page!));

    [Fact]
    public void SettingsPages_AlwaysUseTheSmallestTier()
    {
        var smallest = Enum.GetValues<TextScale>().MinBy(ThemeResolver.GetFontScale);

        Assert.Equal(TextScale.ExtraSmall, SettingsTypography.TextScale);
        Assert.Equal(smallest, SettingsTypography.TextScale);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void SettingsSizes_DoNotDependOnTheAppTextSize(TextScale appTextScale)
    {
        // The settings tier is fixed; only the app-wide sizes follow the user's choice.
        Assert.Equal(0.75, SettingsTypography.FontScale);
        Assert.Equal(0.75, SettingsTypography.SpacingScale);
        Assert.True(SettingsTypography.FontScale <= ThemeResolver.GetFontScale(appTextScale));
        Assert.True(SettingsTypography.SpacingScale <= SizeScaler.GetSpacingScale(appTextScale));
    }

    [Fact]
    public void GetAppTierKey_PrefixesTheFontSizeKey()
    {
        Assert.Equal("AppTierFontSizeBody", SettingsTypography.GetAppTierKey("FontSizeBody"));
        Assert.Throws<ArgumentException>(() => SettingsTypography.GetAppTierKey(" "));
    }

    [Theory]
    [MemberData(nameof(SettingsPages))]
    public void EverySettingsPage_MergesTheFixedSettingsSizes(string route)
    {
        var page = LoadPage(route);
        var merged = page.Descendants().Where(e => e.Name.LocalName == "ResourceDictionary.MergedDictionaries");

        Assert.Contains(merged.SelectMany(e => e.Elements()), e => e.Name.LocalName == SettingsSizesElement);
        Assert.Equal("ContentPage.Resources", merged.Single().Parent!.Parent!.Name.LocalName);
    }

    [Theory]
    [MemberData(nameof(AppPages))]
    public void AppPages_KeepTheUsersTextSize(string page)
    {
        Assert.DoesNotContain(LoadPage(page).Descendants(), e => e.Name.LocalName == SettingsSizesElement);
    }

    [Fact]
    public void AppearancePreview_ShowsTheAppWideTextSize()
    {
        var fontKeys = ThemeSizeResources.FontSizes().Keys.Select(SettingsTypography.GetAppTierKey).ToHashSet();
        var previewSizes = LoadPage(Routes.AppearanceSettings).Descendants()
            .Where(e => e.Name.LocalName == "Label")
            .Select(e => (string?)e.Attribute("FontSize"))
            .OfType<string>()
            .ToArray();

        Assert.NotEmpty(previewSizes);
        Assert.All(previewSizes, size => Assert.Contains(
            size.Replace("{DynamicResource ", string.Empty, StringComparison.Ordinal).TrimEnd('}'), fontKeys));
    }

    private static XElement LoadPage(string route) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", $"{route}.xaml")).Root!;
}
