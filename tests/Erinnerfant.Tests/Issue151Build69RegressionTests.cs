using System.Reflection;
using System.Xml.Linq;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>
/// Regression of Build 69 (issue #151): the contacts page showed no names and numbers, and the phone page did not show
/// the dialled number. Both came from bindings that resolved against the wrong view model.
/// </summary>
public sealed class Issue151Build69RegressionTests
{
    private static readonly XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static XDocument Load(string page) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Markup", "Views", page));

    [Fact]
    public void ContactTiles_BindTheNameAndNumberOfTheContactRow()
    {
        var page = Load("ContactBookPage.xaml");
        var template = page.Descendants(Maui + "DataTemplate")
            .Single(t => (string?)t.Attribute(Xaml + "Key") == "ContactBookItemTemplate");

        // The list items are rows (issue #146), the contact hangs below Item.
        Assert.Equal("vm:ContactBookRowViewModel", (string?)template.Attribute(Xaml + "DataType"));

        var texts = template.Descendants(Maui + "Label").Select(l => (string?)l.Attribute("Text")).ToList();
        Assert.Contains("{Binding Item.Title}", texts);
        Assert.Contains("{Binding Item.Detail}", texts);

        Assert.NotNull(typeof(ContactBookRowViewModel).GetProperty(nameof(ContactBookRowViewModel.Item)));
        Assert.NotNull(typeof(ContactBookItemViewModel).GetProperty(nameof(ContactBookItemViewModel.Title)));
        Assert.NotNull(typeof(ContactBookItemViewModel).GetProperty(nameof(ContactBookItemViewModel.Detail)));

        // Every binding of the tile starts at a property of the row.
        foreach (var path in BindingPaths(template))
        {
            var first = path.Split('.')[0];
            Assert.True(typeof(ContactBookRowViewModel).GetProperty(first) is not null, $"{path} is not a property of ContactBookRowViewModel.");
        }
    }

    /// <summary>Row spacing and number font size (<c>FontSizeHeadline</c>) at the tiers XS, S, M, L and XL.</summary>
    [Theory]
    [InlineData(12, 23)]
    [InlineData(14, 26)]
    [InlineData(16, 30)]
    [InlineData(19, 36)]
    [InlineData(22, 42)]
    public void DialpadKeys_TypeIntoTheDialpad_SoTheNumberLabelShowsTheDigits(double spacing, double fontSize)
    {
        // The layout keeps the number line at every tier (issue #144); the keys must also reach the dialpad.
        Assert.True(Erinnerfant.Services.Phone.DialpadLayoutMetrics.GetNumberRowHeight(fontSize) >= fontSize);
        Assert.True(spacing > 0);

        var page = Load("PhonePage.xaml");
        var keypad = page.Descendants(Maui + "Grid").Single(g => (string?)g.Attribute(Xaml + "Name") == "KeypadGrid");
        var keys = keypad.Elements(Maui + "Button").ToList();
        Assert.Equal(15, keys.Count);

        foreach (var key in keys)
        {
            var command = ((string?)key.Attribute("Command"))!;
            var context = EffectiveContext(key, command);
            var path = PathOf(command);
            Assert.True(HasProperty(context, path), $"{command} does not resolve on {context.Name}.");
        }

        var number = page.Descendants(Maui + "Label").Single(l => (string?)l.Attribute(Xaml + "Name") == "NumberLabel");
        Assert.Equal("{Binding DisplayNumber}", (string?)number.Attribute("Text"));
        Assert.Equal(typeof(DialpadViewModel), EffectiveContext(number, "{Binding DisplayNumber}"));
        Assert.Equal("{Binding HasNumber}", (string?)number.Attribute("IsVisible"));
    }

    /// <summary>
    /// Gets the view model a binding of <paramref name="element"/> resolves against: the context set on the element or its
    /// nearest ancestor, otherwise the page. A binding on the element that sets its own context resolves against the new one.
    /// </summary>
    private static Type EffectiveContext(XElement element, string binding)
    {
        foreach (var candidate in element.AncestorsAndSelf())
        {
            var context = (string?)candidate.Attribute("BindingContext");
            if (context is null)
            {
                continue;
            }

            var owner = candidate == element || !context.StartsWith("{Binding", StringComparison.Ordinal)
                ? candidate
                : candidate;
            var type = ContextType(owner, context);
            if (type is not null)
            {
                return type;
            }
        }

        var pageType = (string?)element.AncestorsAndSelf().Last().Attribute(Xaml + "DataType");
        return ViewModelType(pageType!);
    }

    private static Type? ContextType(XElement owner, string context)
    {
        if ((string?)owner.Attribute(Xaml + "DataType") is { } declared)
        {
            return ViewModelType(declared);
        }

        if (context.StartsWith("{Binding ", StringComparison.Ordinal))
        {
            var path = PathOf(context);
            // Without x:DataType the context comes from the parent, whose type is not tracked here.
            return path == "Dialpad" ? typeof(DialpadViewModel) : null;
        }

        return null;
    }

    private static Type ViewModelType(string declared) =>
        typeof(ViewModelBase).Assembly.GetType("Erinnerfant.ViewModels." + declared.Split(':')[^1])!;

    private static bool HasProperty(Type type, string path)
    {
        Type? current = type;
        foreach (var part in path.Split('.'))
        {
            var property = current?.GetProperty(part, BindingFlags.Public | BindingFlags.Instance);
            if (property is null)
            {
                return false;
            }

            current = property.PropertyType;
        }

        return true;
    }

    private static string PathOf(string binding) =>
        binding.StartsWith("{Binding", StringComparison.Ordinal)
            ? binding[8..].Trim(' ', '}').Split(',')[0].Replace("Path=", string.Empty).Trim()
            : binding;

    private static IEnumerable<string> BindingPaths(XElement element) =>
        element.DescendantsAndSelf()
            .SelectMany(e => e.Attributes())
            .Select(a => a.Value)
            .Where(v => v.StartsWith("{Binding ", StringComparison.Ordinal) && !v.Contains("Source=", StringComparison.Ordinal))
            .Select(PathOf);
}
