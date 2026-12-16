using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Tests;

/// <summary>
/// The Today panel stands directly beneath the header and before the task bar, with a small gap that belongs to the
/// bar, so it disappears with it; the first visible section still leaves out its line. Martin's UI commit b83245f moved the
/// Today panel above the task bar, changing the order of issue #82.
/// </summary>
public sealed class Issue82TaskBarPositionTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static List<XElement> Page() => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Descendants().ToList();

    private static int IndexOf(List<XElement> elements, string name) =>
        elements.FindIndex(e => (string?)e.Attribute(X + "Name") == name);

    [Fact]
    public void Order_IsHeaderHelpStripTodayPanelTaskBarThenTheSections()
    {
        var elements = Page();
        var scroll = elements.FindIndex(e => e.Name.LocalName == "ScrollView");
        var help = elements.FindIndex(e => (string?)e.Attribute("Command") == "{Binding EmergencyHelp.RequestHelpCommand}");
        var taskBar = IndexOf(elements, "TaskBar");
        var panel = elements.FindIndex(e => e.Name.LocalName == "TodayPanelView");
        var sections = IndexOf(elements, "DashboardSections");

        Assert.True(help < scroll, "The help strip stays above the scrolling content.");
        Assert.True(scroll < panel && panel < taskBar && taskBar < sections);
    }

    [Fact]
    public void TaskBarAndTodayPanel_AreDirectSiblings_WithoutAnythingBetween()
    {
        var elements = Page();
        var bar = elements[IndexOf(elements, "TaskBar")];
        var next = bar.ElementsBeforeSelf().Last();

        Assert.Equal("TodayPanelView", next.Name.LocalName);
        Assert.Same(bar.Parent, next.Parent);
    }

    [Fact]
    public void Gaps_BelongToTheTaskBar_SoWithoutOpenTasksNothingLeavesAnEmptyGap()
    {
        var elements = Page();
        var bar = elements[IndexOf(elements, "TaskBar")];
        var panel = elements.First(e => e.Name.LocalName == "TodayPanelView");

        Assert.Equal("{Binding TaskBar.IsVisible}", (string?)bar.Attribute("IsVisible"));
        Assert.Equal("0,1,0,0", (string?)bar.Attribute("Margin"));
        Assert.Null(panel.Attribute("Margin"));

        var margin = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", "Spacing.xaml"))
            .Descendants().Single(e => (string?)e.Attribute(X + "Key") == "DashboardTaskBarSceneMargin").Value;
        Assert.Equal("0,1,0,0", margin.Trim());
    }

    [Fact]
    public void FirstVisibleSection_StillLeavesOutItsLine_WhateverStandsAboveIt()
    {
        // The rule depends on the order and visibility of the sections only, not on the task bar or the Today panel.
        var order = new[] { DashboardSection.Apps, DashboardSection.Contacts, DashboardSection.Places, DashboardSection.Lists };
        var first = DashboardSectionDividers.FirstVisible(order, s => s != DashboardSection.Apps);

        Assert.Equal(DashboardSection.Contacts, first);
        Assert.False(DashboardSectionDividers.ShowsDivider(DashboardSection.Contacts, first));
        Assert.True(DashboardSectionDividers.ShowsDivider(DashboardSection.Places, first));
    }
}
