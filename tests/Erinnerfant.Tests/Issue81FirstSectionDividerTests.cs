using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The faint line above a section title belongs to the section itself and is left out for the first visible section, in every
/// order the admin chooses and whatever sections are hidden or empty (issue #81).
/// </summary>
public sealed class Issue81FirstSectionDividerTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private sealed class FakeOrderService : IDashboardSectionOrderService
    {
        public IReadOnlyList<DashboardSection> Current { get; private set; } = DashboardSectionOrder.Default;

        public bool IsCustom => false;

        public event EventHandler<IReadOnlyList<DashboardSection>>? Changed;

        public void Save(IReadOnlyList<DashboardSection> order)
        {
            Current = order;
            Changed?.Invoke(this, order);
        }

        public void Reset() => Save(DashboardSectionOrder.Default);
    }

    private static DashboardSectionLayoutViewModel Layout(params DashboardSection[] order)
    {
        var service = new FakeOrderService();
        if (order.Length > 0)
        {
            service.Save(order);
        }

        return new DashboardSectionLayoutViewModel(service);
    }

    private static Dictionary<DashboardSection, bool> Dividers(DashboardSectionLayoutViewModel layout) => new()
    {
        [DashboardSection.Contacts] = layout.ContactsShowsDivider,
        [DashboardSection.Places] = layout.PlacesShowsDivider,
        [DashboardSection.Lists] = layout.ListsShowsDivider,
        [DashboardSection.Apps] = layout.AppsShowsDivider,
        [DashboardSection.Appointments] = layout.AppointmentsShowsDivider,
        [DashboardSection.GalleryPhotos] = layout.GalleryPhotosShowsDivider
    };

    [Fact]
    public void DefaultOrder_AllVisible_OnlyTheFirstSectionLeavesOutItsLine()
    {
        var layout = Layout();
        layout.TrackVisibility(_ => true);

        Assert.Equal(
            new Dictionary<DashboardSection, bool> { [DashboardSection.Contacts] = false, [DashboardSection.Places] = true, [DashboardSection.Lists] = true, [DashboardSection.Apps] = true, [DashboardSection.Appointments] = true, [DashboardSection.GalleryPhotos] = true },
            Dividers(layout));
    }

    [Theory]
    [InlineData(DashboardSection.GalleryPhotos)]
    [InlineData(DashboardSection.Appointments)]
    [InlineData(DashboardSection.Apps)]
    [InlineData(DashboardSection.Lists)]
    [InlineData(DashboardSection.Places)]
    [InlineData(DashboardSection.Contacts)]
    public void AnySectionMovedToTheTop_LeavesOutItsOwnLine(DashboardSection top)
    {
        var order = new[] { top }.Concat(DashboardSectionOrder.Default.Where(s => s != top)).ToArray();
        var layout = Layout(order);
        layout.TrackVisibility(_ => true);

        var dividers = Dividers(layout);
        Assert.False(dividers[top]);
        Assert.All(dividers.Where(d => d.Key != top), d => Assert.True(d.Value));
    }

    [Fact]
    public void HiddenOrEmptySectionsAtTheTop_MoveTheMissingLineToTheFirstVisibleOne()
    {
        var layout = Layout(DashboardSection.Places, DashboardSection.Contacts, DashboardSection.Apps, DashboardSection.Lists);
        var visible = new HashSet<DashboardSection> { DashboardSection.Apps, DashboardSection.Lists };
        layout.TrackVisibility(visible.Contains);

        var dividers = Dividers(layout);
        Assert.False(dividers[DashboardSection.Apps]);
        Assert.True(dividers[DashboardSection.Lists]);
    }

    [Fact]
    public void VisibilityChanges_AreFollowedWhenTheSectionsReportThem()
    {
        var layout = Layout();
        var visible = new HashSet<DashboardSection> { DashboardSection.Contacts, DashboardSection.Places };
        layout.TrackVisibility(visible.Contains);
        Assert.False(layout.ContactsShowsDivider);
        Assert.True(layout.PlacesShowsDivider);

        visible.Remove(DashboardSection.Contacts);
        layout.Refresh();

        Assert.False(layout.PlacesShowsDivider);
    }

    [Fact]
    public void Reordering_MovesTheMissingLineWithTheFirstSection()
    {
        var service = new FakeOrderService();
        var layout = new DashboardSectionLayoutViewModel(service);
        layout.TrackVisibility(_ => true);
        Assert.False(layout.ContactsShowsDivider);

        service.Save([DashboardSection.Lists, DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Apps]);
        layout.Refresh();

        Assert.True(layout.ContactsShowsDivider);
        Assert.False(layout.ListsShowsDivider);
    }

    [Fact]
    public void NoVisibleSection_LeavesEveryLineDrawn()
    {
        var layout = Layout();
        layout.TrackVisibility(_ => false);

        Assert.All(Dividers(layout).Values, Assert.True);
    }

    [Fact]
    public void WithoutTracking_EveryLineIsDrawn()
    {
        Assert.All(Dividers(Layout()).Values, Assert.True);
    }

    [Fact]
    public void FirstVisible_FollowsTheOrderAndSkipsHiddenSections()
    {
        var order = new[] { DashboardSection.Apps, DashboardSection.Places, DashboardSection.Contacts, DashboardSection.Lists };

        Assert.Equal(DashboardSection.Apps, DashboardSectionDividers.FirstVisible(order, _ => true));
        Assert.Equal(DashboardSection.Contacts, DashboardSectionDividers.FirstVisible(order, s => s is DashboardSection.Contacts or DashboardSection.Lists));
        Assert.Null(DashboardSectionDividers.FirstVisible(order, _ => false));
    }

    [Fact]
    public void EverySectionHeaderOfTheStartPage_BindsItsLineToItsOwnSectionsFlag()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Root!;
        var headers = page.Descendants().Where(e => e.Name.LocalName == "SectionHeaderView").ToList();
        var bound = headers.Select(h => (string?)h.Attribute("ShowsDivider")).Where(v => v is not null).ToList();

        Assert.Equal(
            ["{Binding SectionLayout.ContactsShowsDivider}", "{Binding SectionLayout.PlacesShowsDivider}", "{Binding SectionLayout.ListsShowsDivider}", "{Binding SectionLayout.AppointmentsShowsDivider}", "{Binding SectionLayout.GalleryPhotosShowsDivider}", "{Binding SectionLayout.AppsShowsDivider}"],
            bound);

        // The drawer headers keep their line: they are not beneath the task bar.
        var drawer = headers.Where(h => h.Attribute("ShowsDivider") is null).ToList();
        Assert.Equal(2, drawer.Count);
    }

    [Fact]
    public void HiddenLine_StaysInTheLayoutSoTheSpacingDoesNotDependOnTheOrder()
    {
        var header = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Controls/SectionHeaderView.xaml"));

        Assert.Contains("Opacity=\"{Binding DividerOpacity}\"", header, StringComparison.Ordinal);
        Assert.DoesNotContain("IsVisible=\"{Binding ShowsDivider}\"", header, StringComparison.Ordinal);
    }
}
