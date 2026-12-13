using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>
/// The one full-width action sheet of the start page (issue #64) that replaced the menus inside the tile columns, which a
/// narrow contact grid squeezed letter by letter (issue #63).
/// </summary>
public class WidgetActionMenuTests
{
    private const string MainPage = "Views/MainPage.xaml";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly WidgetActionMenuViewModel _menus = new();

    [Fact]
    public void ContactMenu_ShowsTheNameAsTitleTheGroupBeneathAndAllActions()
    {
        var calls = 0;
        var contact = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Anna Huber", Group = ContactGroup.Family };
        var avatar = new ContactAvatarViewModel(
            contact,
            "Gestern telefoniert",
            () => Task.CompletedTask,
            [("Anrufen", "c", () => { calls++; return Task.CompletedTask; }), ("Letzte Anrufe", "h", () => Task.CompletedTask)],
            _menus);

        avatar.ToggleMenuCommand.Execute(null);

        Assert.True(_menus.IsOpen);
        Assert.Same(avatar, _menus.OpenItem);
        Assert.Equal("Anna Huber", _menus.Title);
        Assert.True(_menus.HasSubtitle);
        Assert.Equal(["Anrufen", "Letzte Anrufe"], _menus.Actions.Select(a => a.Title));

        _menus.Actions[0].Command.Execute(null);

        Assert.Equal(1, calls);
        Assert.False(_menus.IsOpen);
        Assert.False(avatar.IsMenuOpen);
        Assert.Empty(_menus.Actions);
    }

    [Fact]
    public void PlaceMenu_ShowsTheAddressBeneathTheName()
    {
        var place = new Place { Id = Guid.NewGuid(), Name = "Apotheke", Address = "Hauptstraße 1", Latitude = 48.2, Longitude = 16.4 };
        var tile = new PlaceTileViewModel(place, () => Task.CompletedTask, [("Weg dorthin", "w", () => Task.CompletedTask)], _menus);

        tile.OpenMenuCommand.Execute(null);

        Assert.True(_menus.IsOpen);
        Assert.Equal("Apotheke", _menus.Title);
        Assert.Equal("Hauptstraße 1", _menus.Subtitle);
        Assert.Equal(["Weg dorthin"], _menus.Actions.Select(a => a.Title));
    }

    [Fact]
    public async Task ListMenu_OffersCheckingOffInTheOverlayAndTheFullList()
    {
        var opened = new List<string>();
        var list = new List { Id = Guid.NewGuid(), Title = "Einkauf Samstag", Type = ListType.Shopping };
        var details = new ListDetails(list, [new ListItem { Id = Guid.NewGuid(), ListId = list.Id, Text = "Milch" }]);
        var widget = new DashboardListWidgetViewModel(
            details,
            id => { opened.Add("overlay:" + id); return Task.CompletedTask; },
            id => { opened.Add("full:" + id); return Task.CompletedTask; },
            _menus);

        widget.ToggleMenuCommand.Execute(null);

        Assert.True(widget.HasMenu);
        Assert.Equal("Einkauf Samstag", _menus.Title);
        Assert.Equal("Einkauf · 1 offen", _menus.Subtitle);
        Assert.Equal(["Abhaken", "Ganze Liste öffnen"], _menus.Actions.Select(a => a.Title));

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)_menus.Actions[1].Command).ExecuteAsync(null);
        widget.OpenMenu();
        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)_menus.Actions[0].Command).ExecuteAsync(null);

        Assert.Equal(["full:" + list.Id, "overlay:" + list.Id], opened);
        Assert.False(_menus.IsOpen);
    }

    [Fact]
    public void OpeningAnotherItem_ReplacesTheSheetContent()
    {
        var first = Contact("Anna");
        var second = Contact("Ben");

        first.OpenMenu();
        second.OpenMenu();

        Assert.False(first.IsMenuOpen);
        Assert.True(second.IsMenuOpen);
        Assert.Equal("Ben", _menus.Title);
    }

    [Fact]
    public void CloseCommand_ClosesTheSheet_AsTheCloseButtonAndTheBackdropDo()
    {
        var avatar = Contact("Anna");
        avatar.OpenMenu();

        _menus.CloseCommand.Execute(null);

        Assert.False(_menus.IsOpen);
        Assert.False(avatar.IsMenuOpen);
        Assert.Equal(string.Empty, _menus.Title);
    }

    [Fact]
    public void Sheet_RaisesChangesForItsBindings()
    {
        var changed = new List<string?>();
        _menus.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Contact("Anna").OpenMenu();

        Assert.Contains(nameof(WidgetActionMenuViewModel.IsOpen), changed);
        Assert.Contains(nameof(WidgetActionMenuViewModel.Title), changed);
        Assert.Contains(nameof(WidgetActionMenuViewModel.Actions), changed);
    }

    [Fact]
    public void Overlay_IsAFullWidthDimmedSheetClosedByBackdropAndCloseButton()
    {
        var elements = Load(MainPage).Descendants().ToList();
        var overlay = Named(elements, "ActionMenuOverlay");

        // A direct child of the page grid over both rows, so no tile column limits its width (issue #63).
        Assert.Equal("ContentPage", overlay.Parent!.Parent!.Name.LocalName);
        Assert.Equal("2", (string?)overlay.Attribute("Grid.RowSpan"));
        Assert.Equal("{Binding Menus.IsOpen}", (string?)overlay.Attribute("IsVisible"));
        Assert.Equal("{StaticResource OverlayScrim}", (string?)overlay.Attribute("BackgroundColor"));
        var backdrop = overlay.Element(overlay.Name.Namespace + "Grid.GestureRecognizers")!.Elements().Single();
        Assert.Equal("{Binding Menus.CloseCommand}", (string?)backdrop.Attribute("Command"));

        var sheet = Named(elements, "ActionMenuSheet");
        Assert.Equal("{StaticResource ActionMenuSheetBorder}", (string?)sheet.Attribute("Style"));
        Assert.Null(sheet.Attribute("WidthRequest"));
        Assert.Null(sheet.Attribute("MaximumWidthRequest"));
        Assert.Contains(sheet.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Menus.Title}");
        Assert.Equal("{Binding Menus.Actions}", (string?)Named(elements, "ActionMenuItems").Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{StaticResource ActionMenuItemTemplate}", (string?)Named(elements, "ActionMenuItems").Attribute("BindableLayout.ItemTemplate"));
        var close = Named(elements, "ActionMenuCloseButton");
        Assert.Equal("{Binding Menus.CloseCommand}", (string?)close.Attribute("Command"));
        Assert.Equal("{x:Static strings:AppResources.DashboardActionMenuClose}", (string?)close.Attribute("Text"));

        // Drawn last, so the sheet lies above the list overlay and the app drawer.
        Assert.Same(overlay, overlay.Parent!.Elements().Last());
    }

    [Fact]
    public void ActionButtons_AreAtLeast56High()
    {
        Assert.Equal("{StaticResource ButtonMinHeight}", Setter("ActionMenuItemBorder", "MinimumHeightRequest"));
        Assert.Equal("End", Setter("ActionMenuSheetBorder", "VerticalOptions"));
        Assert.Contains("<x:Double x:Key=\"ButtonMinHeight\">56</x:Double>", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")), StringComparison.Ordinal);
    }

    [Fact]
    public void BackButton_ClosesTheSheetFirst()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Views/MainPage.xaml.cs"));
        var back = code[code.IndexOf("OnBackButtonPressed()", StringComparison.Ordinal)..];

        Assert.True(back.IndexOf("_viewModel.Menus.IsOpen", StringComparison.Ordinal) < back.IndexOf("_viewModel.Lists.IsOverlayOpen", StringComparison.Ordinal));
        Assert.Contains("_viewModel.Menus.CloseCommand.Execute(null)", back, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Controls/ContactWidgetTile.xaml")]
    [InlineData("Controls/PlaceWidgetTile.xaml")]
    [InlineData("Controls/ListWidgetTile.xaml")]
    public void WidgetTiles_HaveAVisibleThreeDotButtonAndLongPressAsAlias(string file)
    {
        var elements = Load(file).Descendants().ToList();

        // The contact tile has a second, separate button for the button-only mode (issue #76).
        var more = Assert.Single(elements, e => e.Name.LocalName == "MoreActionsButton" && e.Attribute("IsSeparate") is null);
        Assert.Equal("{Binding ToggleMenuCommand}", (string?)more.Attribute("Command"));
        Assert.Equal("{Binding HasMenu}", (string?)more.Attribute("IsVisible"));
        Assert.Equal("{Binding MoreActionsDescription}", (string?)more.Attribute("Description"));
        var press = Assert.Single(elements, e => e.Name.LocalName == "PressBehavior");
        Assert.Equal("{Binding OpenMenuCommand}", (string?)press.Attribute("LongPressCommand"));
    }

    [Theory]
    [InlineData(MainPage)]
    [InlineData("Controls/ContactWidgetTile.xaml")]
    [InlineData("Controls/PlaceWidgetTile.xaml")]
    [InlineData("Controls/ListWidgetTile.xaml")]
    [InlineData("Controls/AppWidgetTile.xaml")]
    public void NoMenuIsPlacedInsideATileColumn(string file)
    {
        var elements = Load(file).Descendants().ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "AnchoredMenuPanel");
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("IsOpen") == "{Binding IsMenuOpen}");
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding MenuActions}");
    }

    [Fact]
    public void AnchoredMenuStyles_AreRetired()
    {
        Assert.DoesNotContain("AnchoredMenu", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")), StringComparison.Ordinal);
    }

    private ContactAvatarViewModel Contact(string name) => new(
        new SocialContact { Id = Guid.NewGuid(), DisplayName = name },
        string.Empty,
        () => Task.CompletedTask,
        [("Anrufen", "c", () => Task.CompletedTask)],
        _menus);

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    private static XElement Named(IEnumerable<XElement> elements, string name) =>
        Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);

    private static string? Setter(string style, string property) =>
        (string?)XamlStyles.Find(style).Elements().Single(e => (string?)e.Attribute("Property") == property).Attribute("Value");
}
