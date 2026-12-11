using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Tests;

public class AppearanceResourcesTests
{
    [Fact]
    public void AppearanceTexts_AreGerman()
    {
        Assert.Equal("Wie das Gerät", AppResources.ContrastSystem);
        Assert.Equal("Farben", AppResources.SettingsColorsTitle);
        Assert.Equal("Dynamische Systemfarben (Material You)", AppResources.ColorsDynamic);
        Assert.Equal("Erinnerfant-Blau", AppResources.ColorsErinnerfant);
        Assert.False(string.IsNullOrWhiteSpace(AppResources.SettingsColorsHint));
    }

    [Fact]
    public void SystemFontHint_ShowsTheScaleAsPercent()
    {
        var text = string.Format(CultureInfo.GetCultureInfo("de-AT"), AppResources.SettingsSystemFontHintFormat, 1.3);

        Assert.Contains("130", text, StringComparison.Ordinal);
        Assert.Contains("%", text, StringComparison.Ordinal);
    }
}
