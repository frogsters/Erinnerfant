using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards against mistakes that only show at start-up on a device and that no other test constructs: the start page's view
/// model reading a section before it is assigned (build 37 crashed that way) and XAML that resolves a resource too early.
/// </summary>
public sealed partial class StartupCrashGuardTests
{
    [GeneratedRegex(@"\{StaticResource\s+([^}\s]+)\s*\}")]
    private static partial Regex StaticResourceUse();

    [Fact]
    public void MainViewModel_AssignsEverySectionBeforeItReadsTheirVisibility()
    {
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Navigation", "MainViewModel.cs"));
        var constructor = source[source.IndexOf("public MainViewModel(", StringComparison.Ordinal)..];
        constructor = constructor[..constructor.IndexOf("RefreshFeatures();", StringComparison.Ordinal)];
        var tracking = constructor.IndexOf("TrackSectionVisibility(", StringComparison.Ordinal);

        Assert.True(tracking > 0, "The dividers must follow the section visibility.");
        foreach (var section in new[] { "Contacts", "Places", "Lists", "Apps" })
        {
            var assignment = constructor.IndexOf($"{section} = ", StringComparison.Ordinal);
            Assert.True(assignment >= 0 && assignment < tracking, $"{section} must be assigned before the visibility is read.");
        }

        Assert.DoesNotContain("SectionLayout.TrackVisibility(", constructor);
    }

    [Fact]
    public void StaticResources_AreDefinedInTheSameFileOrInTheAppWideStyles()
    {
        // Theme keys are replaced at run time by the theme service, so a static lookup of one could resolve too early or not at all.
        var appWide = Keys(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml"));
        var problems = new List<string>();

        foreach (var file in MarkupFiles())
        {
            var text = File.ReadAllText(file);
            var own = Keys(file);
            foreach (var key in StaticResourceUse().Matches(text).Select(m => m.Groups[1].Value).Distinct())
            {
                if (!own.Contains(key) && !appWide.Contains(key))
                {
                    problems.Add($"{Path.GetFileName(file)}: {{StaticResource {key}}}");
                }
            }
        }

        Assert.True(problems.Count == 0, "Use DynamicResource for keys the theme service sets:\n" + string.Join('\n', problems));
    }

    [Fact]
    public void ThemeKeys_AreNeverUsedStatically()
    {
        var themeKeys = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Themes"), "*.xaml")
            .SelectMany(Keys).ToHashSet();
        var appWide = Keys(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml"));
        var used = MarkupFiles()
            .SelectMany(f => StaticResourceUse().Matches(File.ReadAllText(f)).Select(m => (File: Path.GetFileName(f), Key: m.Groups[1].Value)))
            .Where(u => themeKeys.Contains(u.Key) && !appWide.Contains(u.Key))
            .Select(u => $"{u.File}: {u.Key}")
            .Distinct()
            .ToList();

        Assert.True(used.Count == 0, "Theme keys must be bound with DynamicResource:\n" + string.Join('\n', used));
    }

    [Fact]
    public void AppWideStyles_DefineEveryStaticResourceBeforeItIsUsed()
    {
        // A {StaticResource} inside a resource dictionary only finds keys declared above it. A forward reference
        // throws a XamlParseException in App.InitializeComponent, so the app closes right at start (issue #135).
        XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";
        var declaredAt = new Dictionary<string, int>();
        var uses = new List<(int Position, string Key)>();
        var position = 0;

        foreach (var element in XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Descendants())
        {
            position++;
            if ((string?)element.Attribute(x + "Key") is { } key)
            {
                declaredAt.TryAdd(key, position);
            }

            var texts = element.Attributes().Select(a => a.Value).Append(element.Nodes().OfType<XText>().Aggregate(string.Empty, (t, n) => t + n.Value));
            foreach (var text in texts)
            {
                uses.AddRange(StaticResourceUse().Matches(text).Select(m => (position, m.Groups[1].Value)));
            }
        }

        var problems = uses
            .Where(u => declaredAt.TryGetValue(u.Key, out var declared) && declared > u.Position)
            .Select(u => $"{{StaticResource {u.Key}}} is used before it is declared")
            .Distinct()
            .ToList();

        Assert.True(problems.Count == 0, "Move the declaration above its first use:\n" + string.Join('\n', problems));
    }

    private static IEnumerable<string> MarkupFiles()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "Markup");
        return new[] { "Views", "Controls", "Shell", "Styles" }
            .SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.xaml"));
    }

    private static HashSet<string> Keys(string file)
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";
        return XDocument.Load(file).Descendants()
            .Select(e => (string?)e.Attribute(x + "Key"))
            .OfType<string>()
            .ToHashSet();
    }
}
