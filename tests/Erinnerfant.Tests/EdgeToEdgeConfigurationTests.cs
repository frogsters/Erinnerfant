using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Android 11+ edge-to-edge and gesture navigation configuration.</summary>
public class EdgeToEdgeConfigurationTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    public static TheoryData<string> Pages => new(
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Markup", "Views"), "*.xaml").Select(Path.GetFileName)!);

    [Fact]
    public void Manifest_OptsIntoPredictiveBackGestures()
    {
        var application = XDocument.Load(MarkupPath("Android", "AndroidManifest.xml")).Root!.Element("application")!;

        Assert.Equal("true", (string?)application.Attribute(AndroidNs + "enableOnBackInvokedCallback"));
    }

    [Fact]
    public void SplashTheme_KeepsTheMauiSplashAndDrawsEdgeToEdge()
    {
        var style = XDocument.Load(MarkupPath("Android", "styles.xml")).Root!.Elements("style")
            .Single(e => (string?)e.Attribute("name") == "Erinnerfant.SplashTheme");
        var items = style.Elements("item").ToDictionary(e => (string)e.Attribute("name")!, e => e.Value.Trim());

        Assert.Equal("Maui.SplashTheme", (string?)style.Attribute("parent"));
        Assert.Equal("@android:color/transparent", items["android:statusBarColor"]);
        Assert.Equal("@android:color/transparent", items["android:navigationBarColor"]);
        Assert.Equal("false", items["android:enforceNavigationBarContrast"]);
        Assert.Equal("shortEdges", items["android:windowLayoutInDisplayCutoutMode"]);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void PageRoot_ObeysSystemBarsCutoutAndKeyboard(string page)
    {
        var root = XDocument.Load(MarkupPath("Views", page)).Root!;
        var content = Content(root);

        if (content.Name.LocalName == "Grid" && Content(content).Name.LocalName == "Image")
        {
            // A page with an illustrated backdrop: the image fills the screen, everything above it obeys the system bars.
            Assert.All(content.Elements().Where(IsElement).Skip(1), ObeysSafeArea);
            return;
        }

        ObeysSafeArea(content);
    }

    private static bool IsElement(XElement element) => !element.Name.LocalName.Contains('.', StringComparison.Ordinal);

    private static XElement Content(XElement element) => element.Elements().First(IsElement);

    private static void ObeysSafeArea(XElement content)
    {
        if (content.Name.LocalName == "ScrollView")
        {
            Assert.Equal("{StaticResource PageScrollView}", (string?)content.Attribute("Style"));
        }
        else
        {
            Assert.Equal("All", (string?)content.Attribute("SafeAreaEdges"));
        }
    }

    [Fact]
    public void PageScrollView_UsesAllSafeAreaEdges()
    {
        var setter = XamlStyles.Find("PageScrollView").Elements().Single(e => e.Name.LocalName == "Setter");

        Assert.Equal("SafeAreaEdges", (string?)setter.Attribute("Property"));
        Assert.Equal("All", (string?)setter.Attribute("Value"));
    }

    internal static string MarkupPath(params string[] parts) =>
        Path.Combine(new[] { AppContext.BaseDirectory, "Markup" }.Concat(parts).ToArray());
}

/// <summary>Reads keyed styles from <c>Resources/Styles/Styles.xaml</c>.</summary>
internal static class XamlStyles
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    public static XElement Find(string key) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!.Elements()
            .Single(e => e.Name.LocalName == "Style" && (string?)e.Attribute(X + "Key") == key);
}
