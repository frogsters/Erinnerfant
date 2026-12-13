using Erinnerfant.Models;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Verifies the task colors that follow the elephant landscape (issue #87).</summary>
public class Issue87SceneGroundColorsTests
{
    private static ThemePalette Palette(PaletteKind palette) => palette switch
    {
        PaletteKind.LightNormal => ThemePalette.FromLookup(Lookup("LightNormal")),
        PaletteKind.DarkNormal => ThemePalette.FromLookup(Lookup("DarkNormal")),
        PaletteKind.LightHigh => ThemePalette.FromLookup(Lookup("LightHigh")),
        _ => ThemePalette.FromLookup(Lookup("DarkHigh"))
    };

    private static Func<string, RgbColor> Lookup(string name)
    {
        var document = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", name + ".xaml"));
        var ns = document.Root!.Name.Namespace;
        var x = (System.Xml.Linq.XNamespace)"http://schemas.microsoft.com/winfx/2009/xaml";
        var values = document.Root.Elements(ns + "Color")
            .Where(e => e.Attribute(x + "Key") is not null)
            .ToDictionary(e => e.Attribute(x + "Key")!.Value, e => RgbColor.Parse(e.Value));
        return key => values[key];
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal, "#5DAA55", "#E2B66A")]
    [InlineData(PaletteKind.DarkNormal, "#2E6B3A", "#9C7640")]
    [InlineData(PaletteKind.LightHigh, "#0A2A66", "#0A2A66")]
    [InlineData(PaletteKind.DarkHigh, "#0A2A66", "#0A2A66")]
    public void Ground_IsTheBottomColorOfTheLandscape(PaletteKind palette, string meadow, string desert)
    {
        var colors = Palette(palette);
        var highContrast = palette is PaletteKind.LightHigh or PaletteKind.DarkHigh;

        Assert.Equal(RgbColor.Parse(meadow), SceneGroundColors.For(TamagotchiScene.Meadow, palette, colors, highContrast).Ground);
        Assert.Equal(RgbColor.Parse(desert), SceneGroundColors.For(TamagotchiScene.Desert, palette, colors, highContrast).Ground);
        Assert.Equal(DashboardColors.For(palette).Meadow, SceneGroundColors.For(TamagotchiScene.Meadow, palette, colors, highContrast).Ground);
        Assert.Equal(DashboardColors.For(palette).Desert, SceneGroundColors.For(TamagotchiScene.Desert, palette, colors, highContrast).Ground);
    }

    [Theory]
    [InlineData(TamagotchiMood.Happy, TamagotchiScene.Meadow)]
    [InlineData(TamagotchiMood.Sad, TamagotchiScene.Desert)]
    [InlineData(TamagotchiMood.Angry, TamagotchiScene.Desert)]
    public void Landscape_FollowsTheMood(TamagotchiMood mood, TamagotchiScene scene)
    {
        Assert.Equal(scene, TamagotchiLandscape.For(mood));
    }

    public static TheoryData<PaletteKind, TamagotchiScene> Combinations => new()
    {
        { PaletteKind.LightNormal, TamagotchiScene.Meadow },
        { PaletteKind.LightNormal, TamagotchiScene.Desert },
        { PaletteKind.DarkNormal, TamagotchiScene.Meadow },
        { PaletteKind.DarkNormal, TamagotchiScene.Desert },
        { PaletteKind.LightHigh, TamagotchiScene.Meadow },
        { PaletteKind.LightHigh, TamagotchiScene.Desert },
        { PaletteKind.DarkHigh, TamagotchiScene.Meadow },
        { PaletteKind.DarkHigh, TamagotchiScene.Desert }
    };

    [Theory]
    [MemberData(nameof(Combinations))]
    public void Texts_StayReadableOnTheGround(PaletteKind palette, TamagotchiScene scene)
    {
        var highContrast = palette is PaletteKind.LightHigh or PaletteKind.DarkHigh;
        var result = SceneGroundColors.For(scene, palette, Palette(palette), highContrast);
        var minimum = highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.NormalText;

        Assert.True(ColorContrastHelper.ContrastRatio(result.OnGround, result.Ground) >= minimum);
        Assert.True(ColorContrastHelper.ContrastRatio(result.OnGroundSecondary, result.Ground) >= minimum);
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void ProgressFill_DiffersFromTheGroundAndKeepsTheTextReadable(PaletteKind palette, TamagotchiScene scene)
    {
        var highContrast = palette is PaletteKind.LightHigh or PaletteKind.DarkHigh;
        var result = SceneGroundColors.For(scene, palette, Palette(palette), highContrast);
        var minimum = highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.NormalText;

        Assert.True(ColorContrastHelper.ContrastRatio(result.Progress, result.Ground) >= 1.2);
        Assert.True(ColorContrastHelper.ContrastRatio(result.OnGround, result.Progress) >= minimum);
    }

    [Fact]
    public void SceneState_RaisesChangedOnlyWhenTheLandscapeChanges()
    {
        var state = new ElephantSceneState();
        var changes = 0;
        state.Changed += (_, _) => changes++;

        Assert.Equal(TamagotchiScene.Meadow, state.Scene);
        state.SetScene(TamagotchiScene.Meadow);
        state.SetScene(TamagotchiScene.Desert);
        state.SetScene(TamagotchiScene.Desert);

        Assert.Equal(TamagotchiScene.Desert, state.Scene);
        Assert.Equal(1, changes);
    }
}
