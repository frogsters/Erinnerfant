using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the order of the start page sections chosen by the admin (issue #72).</summary>
public class Issue72SectionOrderTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void Default_IsTheFormerOrderOfTheStartPage()
    {
        Assert.Equal([DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Lists, DashboardSection.Apps, DashboardSection.Appointments], DashboardSectionOrder.Default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_FallsBackToTheDefaultWithoutAStoredOrder(string? stored)
    {
        Assert.Equal(DashboardSectionOrder.Default, DashboardSectionOrder.Parse(stored, NullLogger.Instance));
    }

    [Fact]
    public void Parse_DropsUnknownAndRepeatedNamesAndAppendsMissingSections()
    {
        var order = DashboardSectionOrder.Parse("Apps, Telescope,Apps,1,Lists", NullLogger.Instance);

        Assert.Equal([DashboardSection.Apps, DashboardSection.Lists, DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Appointments], order);
    }

    [Fact]
    public void FormatAndParse_RoundTrip()
    {
        IReadOnlyList<DashboardSection> order = [DashboardSection.Lists, DashboardSection.Apps, DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Appointments];

        Assert.Equal("Lists,Apps,Contacts,Places,Appointments", DashboardSectionOrder.Format(order));
        Assert.Equal(order, DashboardSectionOrder.Parse(DashboardSectionOrder.Format(order), NullLogger.Instance));
    }

    [Fact]
    public void Move_ShiftsOneSectionAndStopsAtEitherEnd()
    {
        var order = DashboardSectionOrder.Default;

        Assert.Equal([DashboardSection.Contacts, DashboardSection.Lists, DashboardSection.Places, DashboardSection.Apps, DashboardSection.Appointments], DashboardSectionOrder.Move(order, DashboardSection.Lists, -1));
        Assert.Equal([DashboardSection.Apps, DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Lists, DashboardSection.Appointments], DashboardSectionOrder.Move(order, DashboardSection.Apps, -10));
        Assert.Equal(order, DashboardSectionOrder.Move(order, DashboardSection.Contacts, -1));
        Assert.Equal(order, DashboardSectionOrder.Move(order, DashboardSection.Appointments, 1));
    }

    [Fact]
    public void Service_PersistsTheOrderAndReadsItAfterARestart()
    {
        var store = new Dictionary<string, string?>();
        var service = new InMemorySectionOrderService(store);
        IReadOnlyList<DashboardSection>? changed = null;
        service.Changed += (_, order) => changed = order;

        service.Save([DashboardSection.Apps, DashboardSection.Contacts]);

        Assert.Equal("Apps,Contacts,Places,Lists,Appointments", store[DashboardSectionOrder.StorageKey]);
        Assert.Equal(service.Current, changed);
        Assert.True(service.IsCustom);
        Assert.Equal(service.Current, new InMemorySectionOrderService(store).Current);
    }

    [Fact]
    public void Service_ResetReturnsToTheDefaultAndRemovesTheStoredValue()
    {
        var store = new Dictionary<string, string?> { [DashboardSectionOrder.StorageKey] = "Apps,Lists" };
        var service = new InMemorySectionOrderService(store);

        service.Reset();

        Assert.Null(store[DashboardSectionOrder.StorageKey]);
        Assert.False(service.IsCustom);
        Assert.Equal(DashboardSectionOrder.Default, service.Current);
    }

    [Fact]
    public void Layout_PutsEverySectionIntoTheRowOfItsPosition()
    {
        var service = new InMemorySectionOrderService(new Dictionary<string, string?>());
        var layout = new DashboardSectionLayoutViewModel(service);
        Assert.Equal(0, layout.ContactsRow);
        Assert.Equal(3, layout.AppsRow);
        Assert.Equal(4, layout.AppointmentsRow);

        service.Save([DashboardSection.Apps, DashboardSection.Lists, DashboardSection.Places, DashboardSection.Contacts, DashboardSection.Appointments]);
        layout.Refresh();

        Assert.Equal([0, 1, 2, 3, 4], new[] { layout.AppsRow, layout.ListsRow, layout.PlacesRow, layout.ContactsRow, layout.AppointmentsRow });
        Assert.Equal(0, layout.RowOf(DashboardSection.Apps));
    }

    [Fact]
    public void Editor_MovesSectionsSavesAtOnceAndResets()
    {
        var service = new InMemorySectionOrderService(new Dictionary<string, string?>());
        var editor = new DashboardSectionOrderEditorViewModel(service, NullLogger<DashboardSectionOrderEditorViewModel>.Instance);
        Assert.False(editor.ResetCommand.CanExecute(null));
        Assert.False(editor.Items[0].MoveUpCommand.CanExecute(null));
        Assert.False(editor.Items[^1].MoveDownCommand.CanExecute(null));

        editor.Items.Single(i => i.Section == DashboardSection.Apps).MoveUpCommand.Execute(null);

        Assert.Equal([DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Apps, DashboardSection.Lists, DashboardSection.Appointments], service.Current);
        Assert.Equal(DashboardSection.Apps, editor.Items[2].Section);
        Assert.Equal("3", editor.Items[2].PositionText);
        Assert.True(editor.IsCustom);
        Assert.Contains(editor.Items[2].Title, editor.Items[2].MoveUpDescription, StringComparison.Ordinal);

        editor.ResetCommand.Execute(null);

        Assert.Equal(DashboardSectionOrder.Default, service.Current);
        Assert.False(editor.IsCustom);
    }

    [Fact]
    public void StartPage_PlacesTheSectionsInTheRowsOfTheChosenOrder()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Descendants().ToList();
        var grid = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "DashboardSections");

        Assert.Equal("Auto,Auto,Auto,Auto,Auto", (string?)grid.Attribute("RowDefinitions"));
        foreach (var (section, row) in new[] { ("ContactsSection", "ContactsRow"), ("PlacesSection", "PlacesRow"), ("ListsSection", "ListsRow"), ("AppsSection", "AppsRow"), ("AppointmentsSection", "AppointmentsRow") })
        {
            var layout = Assert.Single(grid.Elements(), e => (string?)e.Attribute(X + "Name") == section);
            Assert.Equal($"{{Binding SectionLayout.{row}}}", (string?)layout.Attribute("Grid.Row"));
            Assert.NotNull(layout.Attribute("IsVisible"));
        }
    }

    [Fact]
    public void SettingsPage_OffersLargeUpAndDownButtonsAndAReset()
    {
        var elements = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/DashboardWidgetSettingsPage.xaml")).Descendants().ToList();
        var panel = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "SectionOrderPanel");
        var buttons = panel.Descendants().Where(e => e.Name.LocalName == "Button" && ((string?)e.Attribute("Command"))?.StartsWith("{Binding Move", StringComparison.Ordinal) == true).ToList();

        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("{StaticResource ButtonMinHeight}", (string?)b.Attribute("MinimumWidthRequest")));
        Assert.All(buttons, b => Assert.NotNull(b.Attribute("SemanticProperties.Description")));
        Assert.Contains(panel.Descendants(), e => (string?)e.Attribute("Command") == "{Binding ResetCommand}");
    }

    private sealed class InMemorySectionOrderService : DashboardSectionOrderService
    {
        public InMemorySectionOrderService(Dictionary<string, string?> store)
            : base(key => store.GetValueOrDefault(key), (key, value) => store[key] = value, NullLogger.Instance)
        {
        }
    }
}
