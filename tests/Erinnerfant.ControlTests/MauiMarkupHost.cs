using System.Reflection;
using System.Xml.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Erinnerfant.ControlTests;

/// <summary>
/// Inflates the app's XAML files at runtime: the XAML compiler of the app project is not available on net10.0,
/// so the host strips <c>x:Class</c> and binds the clr namespaces to this test assembly.
/// </summary>
internal static class MauiMarkupHost
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";
    private static readonly string AssemblyName = typeof(MauiMarkupHost).Assembly.GetName().Name!;
    private static readonly object Gate = new();

    /// <summary>The theme palette files shipped by the app.</summary>
    public static readonly string[] Themes = ["LightNormal", "LightHigh", "DarkNormal", "DarkHigh"];

    /// <summary>Loads the app's own markup file from the test output.</summary>
    public static XDocument Load(params string[] relativePath) =>
        XDocument.Load(Path.Combine([AppContext.BaseDirectory, "Markup", .. relativePath]));

    /// <summary>Loads the markup of a control into <paramref name="target"/>, as the generated InitializeComponent does.</summary>
    public static void Inflate(BindableObject target, string markupFile)
    {
        var document = Load(markupFile);
        document.Root!.Attribute(X + "Class")?.Remove();
        Microsoft.Maui.Controls.Xaml.Extensions.LoadFromXaml(target, Rewrite(document));
    }

    /// <summary>
    /// Runs <paramref name="action"/> with an application whose resources hold the given theme, the sizes and the
    /// central microphone styles. The MAUI application is a process-wide singleton, so runs are serialized.
    /// </summary>
    public static void WithApplication(string theme, Action action)
    {
        lock (Gate)
        {
            var application = Application.Current ?? new Application();
            application.Resources = BuildResources(theme);
            action();
        }
    }

    private static ResourceDictionary BuildResources(string theme)
    {
        var resources = new ResourceDictionary();
        resources.MergedDictionaries.Add(Dictionary(Load("Themes", theme + ".xaml")));
        resources.MergedDictionaries.Add(Dictionary(Load("Themes", "Sizes.xaml")));
        resources.MergedDictionaries.Add(Dictionary(MicrophoneStyles()));
        return resources;
    }

    private static ResourceDictionary Dictionary(XDocument document)
    {
        document.Root!.Attribute(X + "Class")?.Remove();
        var dictionary = new ResourceDictionary();
        Microsoft.Maui.Controls.Xaml.Extensions.LoadFromXaml(dictionary, Rewrite(document));
        return dictionary;
    }

    /// <summary>The styles of Styles.xaml that target the microphone button, with the same namespaces and content.</summary>
    private static XDocument MicrophoneStyles()
    {
        var source = Load("Styles.xaml").Root!;
        var root = new XElement(source.Name, source.Attributes());
        foreach (var style in source.Elements().Where(e => ((string?)e.Attribute("TargetType"))?.EndsWith("MicrophoneIconButton", StringComparison.Ordinal) == true))
        {
            root.Add(new XElement(style));
        }

        return new XDocument(root);
    }

    private static string Rewrite(XDocument document)
    {
        var text = document.ToString();
        foreach (var clr in new[] { "Erinnerfant.Controls", "Erinnerfant.Resources" })
        {
            text = text.Replace($"clr-namespace:{clr}\"", $"clr-namespace:{clr};assembly={AssemblyName}\"", StringComparison.Ordinal);
        }

        return text;
    }
}
