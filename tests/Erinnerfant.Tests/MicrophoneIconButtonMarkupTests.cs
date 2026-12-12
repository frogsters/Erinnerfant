using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the microphone button: its resting glyph must be drawn by a label inside a border, not by a native
/// Button whose text stayed blank on Android until the first tap.
/// </summary>
public class MicrophoneIconButtonMarkupTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void MicrophoneControl_DrawsTheGlyphWithALabelInsideABorder()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "MicrophoneIconButton.xaml")).Root!;
        var border = Assert.Single(root.Descendants(), e => e.Name.LocalName == "Border");
        var label = Assert.Single(border.Descendants(), e => e.Name.LocalName == "Label");

        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName is "Button" or "ImageButton");
        Assert.Equal("{x:Static res:Icons.Microphone}", (string?)label.Attribute("Text"));
        Assert.Equal("{x:Static res:Icons.FontAlias}", (string?)label.Attribute("FontFamily"));
    }

    [Fact]
    public void MicrophoneControl_FallsBackToTheMicrophoneGlyphWhenTheTextIsEmpty()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Controls", "MicrophoneIconButton.cs"));

        Assert.Contains("typeof(MicrophoneIconButton), Icons.Microphone", code);
        Assert.Contains("string.IsNullOrEmpty(Text) ? Icons.Microphone : Text", code);
        Assert.Contains(": ContentView", code);
    }

    [Theory]
    [InlineData("MicrophoneButton")]
    [InlineData("GameMicrophoneButton")]
    public void MicrophoneStyles_SetRestingFillAndGlyphColorExplicitly(string key)
    {
        var style = Assert.Single(Styles().Elements(), e => (string?)e.Attribute(X + "Key") == key);
        var setters = style.Elements().Where(e => e.Name.LocalName == "Setter")
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);

        Assert.Equal("{DynamicResource Surface}", setters["FillColor"]);
        Assert.Contains("DynamicResource", setters["TextColor"]);
        Assert.NotEqual(setters["FillColor"], setters["TextColor"]);
    }

    [Fact]
    public void MicrophoneStyle_HighlightsListeningWithContrastingColors()
    {
        var style = Assert.Single(Styles().Elements(), e => (string?)e.Attribute(X + "Key") == "MicrophoneButton");
        var trigger = Assert.Single(style.Descendants(), e => e.Name.LocalName == "Trigger");
        var setters = trigger.Elements().ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);

        Assert.Equal("IsListening", (string?)trigger.Attribute("Property"));
        Assert.Equal("{DynamicResource Primary}", setters["FillColor"]);
        Assert.Equal("{DynamicResource OnPrimary}", setters["TextColor"]);
    }

    [Theory]
    [InlineData("LogEventPage.xaml")]
    [InlineData("ListDetailPage.xaml")]
    [InlineData("CallNotePage.xaml")]
    [InlineData("DiceQuizPage.xaml")]
    public void Pages_BindTheMicrophoneGlyphOfTheVoiceInput(string page)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", page)).Root!;
        var microphones = root.Descendants().Where(e => e.Name.LocalName == "MicrophoneIconButton").ToList();

        Assert.NotEmpty(microphones);
        Assert.All(microphones, m => Assert.Equal("{Binding Voice.ButtonGlyph}", (string?)m.Attribute("Text")));
    }

    private static XElement Styles() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
}
