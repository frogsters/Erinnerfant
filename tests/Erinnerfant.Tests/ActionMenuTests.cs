using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Opening, toggling and closing the menus of start page items (issues #29, #64).</summary>
public class ActionMenuTests
{
    private readonly WidgetActionMenuViewModel _coordinator = new();

    [Fact]
    public void OpeningAMenu_ClosesThePreviousOne()
    {
        var first = new TestItem(_coordinator, "Anna");
        var second = new TestItem(_coordinator, "Ben");

        first.OpenMenu();
        second.OpenMenu();

        Assert.False(first.IsMenuOpen);
        Assert.True(second.IsMenuOpen);
        Assert.Same(second, _coordinator.OpenItem);
    }

    [Fact]
    public void ThreeDotButton_TogglesTheMenu()
    {
        var item = new TestItem(_coordinator, "Anna");

        item.ToggleMenuCommand.Execute(null);
        Assert.True(item.IsMenuOpen);

        item.ToggleMenuCommand.Execute(null);
        Assert.False(item.IsMenuOpen);
        Assert.Null(_coordinator.OpenItem);
    }

    [Fact]
    public async Task ChoosingAnAction_ClosesTheMenuAndRunsIt()
    {
        var item = new TestItem(_coordinator, "Anna");
        item.OpenMenu();

        item.MenuActions[0].Command.Execute(null);
        await Task.Yield();

        Assert.False(item.IsMenuOpen);
        Assert.Equal(1, item.Runs);
    }

    [Fact]
    public void ItemWithoutActions_HasNoMenuAndNeverOpens()
    {
        var item = new TestItem(_coordinator, "Anna", withActions: false);

        item.OpenMenu();

        Assert.False(item.HasMenu);
        Assert.False(item.IsMenuOpen);
    }

    [Fact]
    public void CloseAll_ClosesTheOpenMenu()
    {
        var item = new TestItem(_coordinator, "Anna");
        item.OpenMenu();

        _coordinator.CloseAll();

        Assert.False(item.IsMenuOpen);
        Assert.Null(_coordinator.OpenItem);
    }

    [Fact]
    public void ThreeDotButton_NamesTheItem()
    {
        Assert.Equal("Weitere Aktionen für Anna", new TestItem(_coordinator, "Anna").MoreActionsDescription);
    }

    private sealed class TestItem : ActionMenuItemViewModel
    {
        private readonly string _name;

        public TestItem(WidgetActionMenuViewModel coordinator, string name, bool withActions = true)
            : base(coordinator)
        {
            _name = name;
            SetMenuActions(withActions
                ? [("Anrufen", "x", () =>
                    {
                        Runs++;
                        return Task.CompletedTask;
                    })]
                : []);
        }

        public int Runs { get; private set; }

        public override string AccessibleName => _name;
    }
}
