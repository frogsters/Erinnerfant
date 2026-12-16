using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Verifies the WCAG contrast of every palette by reading the XAML files.</summary>
public class PaletteContrastTests
{
    public static TheoryData<string, bool> Palettes => new()
    {
        { "LightNormal", false },
        { "DarkNormal", false },
        { "LightHigh", true },
        { "DarkHigh", true }
    };

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Palette_MeetsAllContrastRules(string palette, bool highContrast)
    {
        var violations = PaletteContrastRules.FindViolations(PaletteXaml.LoadPalette(palette), highContrast);

        Assert.True(violations.Count == 0, $"{palette}: {string.Join(", ", violations)}");
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Palette_DefinesExactlyTheSharedKeys(string palette, bool _)
    {
        var colors = PaletteXaml.LoadColors(palette);

        // EmergencyText was added to every palette by Martin's UI commit dfa4748 for the emergency countdown and confirmation.
        Assert.Equal(ThemePalette.Keys.Append("EmergencyText").Order(), colors.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Brushes_MirrorTheirColors(string palette, bool _)
    {
        var colors = PaletteXaml.LoadColors(palette);
        var brushes = PaletteXaml.LoadBrushes(palette);

        Assert.Equal(ThemeColorKeys.Brushes.Keys.Order(), brushes.Keys.Order());
        foreach (var (brush, color) in ThemeColorKeys.Brushes)
        {
            Assert.Equal(colors[color], brushes[brush]);
        }
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void HelpButton_IsLightTextOnRedAndOutlinedAgainstThePage(string palette, bool highContrast)
    {
        var colors = PaletteXaml.LoadPalette(palette);

        Assert.Contains(new ContrastPair(ThemeColorKeys.OnEmergency, ThemeColorKeys.Emergency), PaletteContrastRules.TextPairs);
        Assert.Contains(new ContrastPair(ThemeColorKeys.OnEmergency, ThemeColorKeys.EmergencyPressed), PaletteContrastRules.TextPairs);
        Assert.Contains(new ContrastPair(ThemeColorKeys.EmergencyStroke, ThemeColorKeys.PageBackground), PaletteContrastRules.ComponentPairs);
        Assert.True(colors.Emergency.R > 2 * Math.Max(colors.Emergency.G, colors.Emergency.B), $"{palette}: the help button must be red.");
        Assert.True(ColorContrastHelper.MeetsContrast(colors.OnEmergency, colors.Emergency, PaletteContrastRules.TextMinimum(highContrast)));
    }

    [Fact]
    public void Rules_RequireAaForNormalAndAaaForHighContrast()
    {
        Assert.Equal(4.5, PaletteContrastRules.TextMinimum(highContrast: false));
        Assert.Equal(7.0, PaletteContrastRules.TextMinimum(highContrast: true));
        Assert.Equal(3.0, PaletteContrastRules.ComponentMinimum(highContrast: false));
        Assert.Equal(7.0, PaletteContrastRules.ComponentMinimum(highContrast: true));
    }

    [Fact]
    public void FindViolations_ReportsUnreadablePairs()
    {
        var palette = PaletteXaml.LoadPalette("LightNormal").With(ThemeColorKeys.TextSecondary, RgbColor.Parse("#C0C0C0"));

        var violations = PaletteContrastRules.FindViolations(palette, highContrast: false);

        Assert.Contains(new ContrastPair(ThemeColorKeys.TextSecondary, ThemeColorKeys.PageBackground), violations);
        Assert.Contains(new ContrastPair(ThemeColorKeys.TextSecondary, ThemeColorKeys.Surface), violations);
    }
}
