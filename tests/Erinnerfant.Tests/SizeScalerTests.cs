using System.Text.RegularExpressions;
using Erinnerfant.Models;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public partial class SizeScalerTests
{
    private static readonly TextScale[] TiersFromSmallest =
        [TextScale.ExtraSmall, TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge];

    public static TheoryData<string> MarkupFiles => new(
        new[] { "Views", "Controls", "Styles" }
            .SelectMany(folder => Directory.GetFiles(EdgeToEdgeConfigurationTests.MarkupPath(folder), "*.xaml"))
            .Select(path => Path.GetRelativePath(EdgeToEdgeConfigurationTests.MarkupPath(), path)));

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void GetSpacingScale_IsProportionalToTheTextSizeTier(TextScale scale)
    {
        Assert.Equal(ThemeResolver.GetFontScale(scale), SizeScaler.GetSpacingScale(scale));
    }

    [Fact]
    public void Spacing_GrowsFromExtraSmallToExtraLarge()
    {
        var pageMargin = ThemeSizeResources.Spacing()["SpacingM"][0];
        var scaled = TiersFromSmallest.Select(t => SizeScaler.ScaleSpacing(pageMargin, SizeScaler.GetSpacingScale(t))).ToArray();

        Assert.Equal(new double[] { 12, 14, 16, 19, 22 }, scaled);
    }

    [Theory]
    [InlineData(0, 0.75, 0)]
    [InlineData(-4, 1.0, 0)]
    [InlineData(double.NaN, 1.0, 0)]
    [InlineData(1, 0.75, 1)]
    [InlineData(2, 0.1, 1)]
    [InlineData(10, 0.75, 8)]
    [InlineData(6, 0.75, 5)]
    [InlineData(16, 1.4, 22)]
    public void ScaleSpacing_RoundsToWholeUnitsAndNeverCollapsesNonZeroValues(double value, double factor, double expected)
    {
        Assert.Equal(expected, SizeScaler.ScaleSpacing(value, factor));
    }

    [Theory]
    [InlineData(22, 0.75, 16)]
    [InlineData(32, 0.75, 24)]
    [InlineData(22, 1.4, 31)]
    public void ScaleFontSize_RoundsToWholeUnits(double size, double factor, double expected)
    {
        Assert.Equal(expected, SizeScaler.ScaleFontSize(size, factor));
    }

    [Fact]
    public void ExtraSmall_TightensEverySpacingValue()
    {
        var factor = SizeScaler.GetSpacingScale(TextScale.ExtraSmall);

        Assert.All(ThemeSizeResources.Spacing(), entry => Assert.All(entry.Value, value => Assert.True(
            // A value of MinimumSpacing (e.g. the 1 above the task bar) cannot shrink without collapsing.
            value == 0 || Math.Abs(value) <= SizeScaler.MinimumSpacing || Math.Abs(SizeScaler.ScaleSpacing(Math.Abs(value), factor)) < Math.Abs(value),
            $"{entry.Key} ({value}) does not shrink at text size ExtraSmall.")));
    }

    [Fact]
    public void SpacingDictionary_ContainsTheLayoutKeysButNoTouchTargets()
    {
        var keys = ThemeSizeResources.Spacing().Keys.ToArray();

        Assert.Contains("PagePadding", keys);
        Assert.Contains("CardPadding", keys);
        Assert.Contains("SpacingM", keys);
        Assert.DoesNotContain(keys, key => key.Contains("MinHeight", StringComparison.Ordinal) || key.EndsWith("Size", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(MarkupFiles))]
    public void ScalableSizes_AreOnlyReferencedDynamically(string file)
    {
        // Static lookups would be resolved once against the app resources, before the theme service adds the
        // scaled sizes, and could neither follow the text size nor the fixed size of the settings pages.
        var scalable = ThemeSizeResources.Spacing().Keys.Concat(ThemeSizeResources.FontSizes().Keys).ToHashSet();
        var markup = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(file));

        var staticKeys = StaticResourceReference().Matches(markup).Select(m => m.Groups[1].Value);

        Assert.DoesNotContain(staticKeys, scalable.Contains);
    }

    [Fact]
    public void Styles_NoLongerDefineTheScalableKeys()
    {
        var styles = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml"));

        Assert.All(ThemeSizeResources.Spacing().Keys, key => Assert.DoesNotContain($"x:Key=\"{key}\"", styles, StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\{StaticResource\s+(\w+)\}")]
    private static partial Regex StaticResourceReference();
}
