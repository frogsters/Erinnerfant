using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards issue #137: the shared game frame must pass the binding context on to the game, so answer chips, text
/// fields and the other bound game content are shown and react to taps.
/// </summary>
public class Issue137AnswerInputMarkupTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Theory]
    [InlineData("GameScaffoldView.xaml")]
    [InlineData("BottomSheetView.xaml")]
    public void ContentHosts_DoNotUseAContentPresenterWhichDropsTheBindingContext(string control)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", control)).Root!;

        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName == "ContentPresenter");
    }

    [Theory]
    [InlineData("GameScaffoldView.xaml.cs", "GameAreaHost")]
    [InlineData("GameScaffoldView.xaml.cs", "FooterHost")]
    [InlineData("GameScaffoldView.xaml.cs", "BackgroundHost")]
    [InlineData("BottomSheetView.xaml.cs", "SheetHost")]
    public void ContentHosts_AreGridsThatInheritTheBindingContext(string codeBehind, string host)
    {
        var markup = codeBehind.Replace(".cs", string.Empty, StringComparison.Ordinal);
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", markup)).Root!;
        var element = Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Name") == host);
        var source = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Controls", codeBehind));

        Assert.Equal("Grid", element.Name.LocalName);
        Assert.Contains(host == "SheetHost" ? "SheetHost.Children.Add(content)" : "host.Children.Add(content)", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ImagePuzzlePage")]
    [InlineData("FindHugoPage")]
    [InlineData("DiceQuizPage")]
    [InlineData("StroopPage")]
    [InlineData("SimonSaysPage")]
    [InlineData("ReactionTestPage")]
    [InlineData("DrawingPage")]
    [InlineData("RecallQuizPage")]
    public void GamePage_DoesNotOverrideTheBindingContextOfItsGameContent(string page)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", $"{page}.xaml")).Root!;
        var scaffold = Assert.Single(root.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var content = Assert.Single(scaffold.Elements(), e => e.Name.LocalName == "GameScaffoldView.GameContent");

        Assert.DoesNotContain(content.DescendantsAndSelf(), e => e.Attribute("BindingContext") is not null);
        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName == "ContentPresenter");
    }

    [Fact]
    public void DiceQuiz_AnswerChipsAndTypedAnswerAreBoundAndShownByTheirConditions()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "DiceQuizPage.xaml")).Root!;
        var elements = root.Descendants().ToList();
        XElement Named(string name) => Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);
        var options = Named("AnswerOptions");
        var chip = Assert.Single(options.Descendants(), e => e.Name.LocalName == "Button");
        var entry = Named("ManualAnswerEntry");

        Assert.Equal("{Binding IsAnswering}", (string?)Named("AnswerCard").Attribute("IsVisible"));
        Assert.Equal("{Binding HasOptions}", (string?)Named("AnswerOptionsScroll").Attribute("IsVisible"));
        Assert.Equal("{Binding Options}", (string?)options.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding Text}", (string?)chip.Attribute("Text"));
        Assert.Equal("{Binding ChooseCommand}", (string?)chip.Attribute("Command"));
        Assert.Equal("{Binding ShowManualTextInput}", (string?)entry.Attribute("IsVisible"));
        Assert.Equal("{Binding AnswerText}", (string?)entry.Attribute("Text"));
        Assert.Equal("{Binding SubmitAnswerCommand}", (string?)entry.Attribute("ReturnCommand"));
        Assert.Equal("{Binding SpeakCommand}", (string?)Assert.Single(elements, e => e.Name.LocalName == "MicrophoneIconButton").Attribute("Command"));
    }

    [Fact]
    public void RecallQuiz_AnswerChipsAreBoundAndShownWhilePlaying()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "RecallQuizPage.xaml")).Root!;
        var options = Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Name") == "AnswerOptions");
        var chip = Assert.Single(options.Descendants(), e => e.Name.LocalName == "Button");

        Assert.Equal("{Binding IsPlaying}", (string?)options.Attribute("IsVisible"));
        Assert.Equal("{Binding Options}", (string?)options.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding Text}", (string?)chip.Attribute("Text"));
        Assert.Equal("{Binding ChooseCommand}", (string?)chip.Attribute("Command"));
    }
}
