using Erinnerfant.Controls;
using Microsoft.Maui.Controls;

namespace Erinnerfant.ControlTests;

/// <summary>
/// Runs the equal-column grid of the start page rows (issues #41, #54): every child gets its own column, and columns and
/// column indexes are only written when they really change, so a row does not lay itself out again for nothing.
/// </summary>
public sealed class UniformColumnGridRuntimeTests
{
    [Fact]
    public void Children_LandInTheirOwnColumns()
    {
        var grid = new UniformColumnGrid { ColumnCount = 3 };
        var children = new[] { new Label(), new Label(), new Label() };
        foreach (var child in children)
        {
            grid.Children.Add(child);
        }

        Assert.Equal(3, grid.ColumnDefinitions.Count);
        Assert.All(grid.ColumnDefinitions, c => Assert.Equal(GridLength.Star, c.Width));
        Assert.Equal([0, 1, 2], children.Select(Grid.GetColumn));

        grid.Children.Remove(children[0]);
        Assert.Equal([0, 1], new[] { children[1], children[2] }.Select(Grid.GetColumn));
    }

    [Fact]
    public void AddingAChild_DoesNotRewriteTheColumnsOfTheChildrenBefore()
    {
        var grid = new UniformColumnGrid { ColumnCount = 4 };
        var first = new Label();
        grid.Children.Add(first);
        var writes = 0;
        first.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == Grid.ColumnProperty.PropertyName)
            {
                writes++;
            }
        };

        grid.Children.Add(new Label());
        grid.Children.Add(new Label());

        Assert.Equal(0, writes);
    }

    [Fact]
    public void TheSameColumnCount_KeepsTheColumnDefinitions()
    {
        var grid = new UniformColumnGrid { ColumnCount = 3 };
        var columns = grid.ColumnDefinitions;

        grid.ColumnCount = 3;
        Assert.Same(columns, grid.ColumnDefinitions);

        grid.ColumnCount = 2;
        Assert.NotSame(columns, grid.ColumnDefinitions);
        Assert.Equal(2, grid.ColumnDefinitions.Count);
    }

    [Fact]
    public void ACountBelowOne_KeepsOneColumn()
    {
        var grid = new UniformColumnGrid { ColumnCount = 0 };

        Assert.Single(grid.ColumnDefinitions);
    }
}
