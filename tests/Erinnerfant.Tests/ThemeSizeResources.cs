using System.Globalization;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Reads the base font sizes and spacing values of <c>Resources/Themes</c> without MAUI.</summary>
internal static class ThemeSizeResources
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    /// <summary>Gets the keys and base values of <c>Sizes.xaml</c>.</summary>
    public static IReadOnlyDictionary<string, double> FontSizes() =>
        Load("Sizes.xaml").ToDictionary(e => e.Key, e => Parse(e.Value)[0]);

    /// <summary>Gets the keys and base values of <c>Spacing.xaml</c>; thicknesses yield one value per given component.</summary>
    public static IReadOnlyDictionary<string, double[]> Spacing() =>
        Load("Spacing.xaml").ToDictionary(e => e.Key, e => Parse(e.Value));

    private static IEnumerable<(string Key, string Value)> Load(string file) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", file)).Root!.Elements()
            .Select(e => ((string)e.Attribute(X + "Key")!, e.Value.Trim()));

    private static double[] Parse(string value) =>
        value.Split(',').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
}
