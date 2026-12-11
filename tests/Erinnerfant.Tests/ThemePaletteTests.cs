using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public class ThemePaletteTests
{
    [Fact]
    public void Keys_AreUniqueAndResolvable()
    {
        var palette = PaletteXaml.LoadPalette("LightNormal");

        Assert.Equal(16, ThemePalette.Keys.Count);
        Assert.Equal(ThemePalette.Keys.Count, ThemePalette.Keys.Distinct().Count());
        Assert.All(ThemePalette.Keys, key => _ = palette[key]);
    }

    [Fact]
    public void FromLookup_MapsEveryKeyToItsProperty()
    {
        var palette = PaletteXaml.LoadPalette("LightNormal");

        Assert.Equal(RgbColor.Parse("#1D5BBF"), palette.Primary);
        Assert.Equal(RgbColor.Parse("#F6F7F9"), palette.PageBackground);
        Assert.Equal(palette.OnPrimary, palette[ThemeColorKeys.OnPrimary]);
    }

    [Fact]
    public void With_ReplacesOnlyTheGivenKey()
    {
        var palette = PaletteXaml.LoadPalette("DarkNormal");

        var changed = palette.With(ThemeColorKeys.Primary, RgbColor.White);

        Assert.Equal(RgbColor.White, changed.Primary);
        Assert.Equal(palette with { Primary = RgbColor.White }, changed);
    }

    [Fact]
    public void Indexer_RejectsUnknownKeys()
    {
        var palette = PaletteXaml.LoadPalette("DarkNormal");

        Assert.Throws<KeyNotFoundException>(() => palette["Unknown"]);
    }
}
