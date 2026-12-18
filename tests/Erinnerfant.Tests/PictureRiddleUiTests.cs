using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

public sealed class PictureRiddleUiTests
{
    [Fact]
    public void QuizLaunchRequest_RoundTripsPictureRiddleAndKnowledge()
    {
        var day = new DateOnly(2026, 12, 18);

        var riddle = QuizLaunchRequest.ForPictureRiddle(day);
        var parsedRiddle = QuizLaunchRequest.Parse(riddle.ToParameters(), day.AddDays(-1));
        Assert.Equal(QuizQuestionSourceKind.PictureRiddle, parsedRiddle.Source);
        Assert.Equal(day, parsedRiddle.Day);

        var knowledge = QuizLaunchRequest.ForKnowledge(day);
        var parsedKnowledge = QuizLaunchRequest.Parse(knowledge.ToParameters(), day.AddDays(-1));
        Assert.Equal(QuizQuestionSourceKind.Knowledge, parsedKnowledge.Source);
        Assert.Equal(day, parsedKnowledge.Day);
    }

    [Theory]
    [InlineData("Views/RecallQuizPage.xaml")]
    [InlineData("Views/GalleryEditPage.xaml")]
    public void XamlPages_ObeyLayoutAndBindingContextRules(string relativePath)
    {
        var repoRoot = FindRepoRoot();
        var fullPath = Path.Combine(repoRoot, relativePath);
        Assert.True(File.Exists(fullPath), $"Expected XAML file at {fullPath}");

        var doc = XDocument.Load(fullPath);
        Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName == "ContentPresenter");

        foreach (var grid in doc.Descendants().Where(e => e.Name.LocalName == "Grid"))
        {
            foreach (var child in grid.Elements())
            {
                var hasBindingContext = child.Attribute("BindingContext") is not null;
                var hasIsVisible = child.Attribute("IsVisible") is not null;
                Assert.False(hasBindingContext && hasIsVisible,
                    $"{relativePath}: Grid child <{child.Name.LocalName}> must not set both BindingContext and IsVisible.");
            }
        }
    }

    [Fact]
    public void RecallQuizPage_ContainsPictureRiddleControlsInsideGameScaffold()
    {
        var repoRoot = FindRepoRoot();
        var xaml = File.ReadAllText(Path.Combine(repoRoot, "Views/RecallQuizPage.xaml"));
        Assert.Contains("GameScaffoldView", xaml, StringComparison.Ordinal);
        Assert.Contains("PromptPhotoCard", xaml, StringComparison.Ordinal);
        Assert.Contains("ImageAnswerOptions", xaml, StringComparison.Ordinal);
        Assert.Contains("DontKnowButton", xaml, StringComparison.Ordinal);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }
}
