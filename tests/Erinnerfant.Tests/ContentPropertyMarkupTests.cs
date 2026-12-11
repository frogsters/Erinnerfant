using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the 1.7 black screen on start: a control that declares its own <c>[ContentProperty]</c> must set its
/// template through an explicit property element such as <c>&lt;ContentView.Content&gt;</c>. An implicit child
/// of the root element is assigned to the declared content property instead, which can nest the template inside
/// itself and hang the UI thread.
/// </summary>
public partial class ContentPropertyMarkupTests
{
    /// <summary>Every page and control markup file of the app.</summary>
    public static TheoryData<string> MarkupFiles()
    {
        var data = new TheoryData<string>();
        foreach (var folder in new[] { "Views", "Controls" })
        {
            foreach (var file in Directory.GetFiles(EdgeToEdgeConfigurationTests.MarkupPath(folder), "*.xaml").Order(StringComparer.Ordinal))
            {
                data.Add($"{folder}/{Path.GetFileName(file)}");
            }
        }

        return data;
    }

    [Fact]
    public void CodeBehindFiles_AreAvailable()
    {
        Assert.True(File.Exists(CodeBehindPath("Controls/InteractiveWidgetCard.xaml")));
    }

    [Theory]
    [MemberData(nameof(MarkupFiles))]
    public void CustomContentProperty_IsNeverSetImplicitlyByTheOwnMarkup(string markup)
    {
        var codeBehind = CodeBehindPath(markup);
        if (!File.Exists(codeBehind) || !CustomContentProperty().IsMatch(File.ReadAllText(codeBehind)))
        {
            return;
        }

        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(markup)).Root!;
        var implicitChildren = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).Select(e => e.Name.LocalName);
        Assert.Empty(implicitChildren);
    }

    private static string CodeBehindPath(string markup) =>
        EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", $"{markup}.cs");

    [GeneratedRegex(@"\[ContentProperty\((?!nameof\(Content\)\)|""Content""\))")]
    private static partial Regex CustomContentProperty();
}
