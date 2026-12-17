using Erinnerfant.Models;
using Erinnerfant.Services.Navigation;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The admin editor of the bottom navigation and how the shell and the startup use it (issue #98).</summary>
public sealed class Issue98BottomNavigationEditorTests
{
    [Fact]
    public void Editor_ListsChosenAndAddableEntries()
    {
        var editor = CreateEditor(new Issue98BottomNavigationTests.Store());

        Assert.Equal(["Aufgaben", "Termine", "Listen", "Telefon"], editor.Chosen.Select(i => i.Title));
        Assert.Equal(["Tagebuch", "Spiele", "Kontakte"], editor.Addable.Select(i => i.Title));
        Assert.True(editor.IsFull);
        Assert.False(editor.Chosen[0].CanMoveUp);
        Assert.True(editor.Chosen[0].CanMoveDown);
        Assert.False(editor.Chosen[^1].CanMoveDown);
        Assert.Equal(["2", "3", "4", "5"], editor.Chosen.Select(i => i.PositionText));
        Assert.False(editor.Addable[0].AddCommand.CanExecute(null));
        Assert.False(editor.ResetCommand.CanExecute(null));
    }

    [Fact]
    public void Editor_RemovingMakesRoom_AndAddingAppends()
    {
        var store = new Issue98BottomNavigationTests.Store();
        var editor = CreateEditor(store);

        editor.Chosen[3].RemoveCommand.Execute(null);
        Assert.False(editor.IsFull);
        Assert.Equal(["Aufgaben", "Termine", "Listen"], editor.Chosen.Select(i => i.Title));
        Assert.True(editor.ResetCommand.CanExecute(null));

        editor.Addable.Single(i => i.Item == BottomNavigationItem.Games).AddCommand.Execute(null);

        Assert.Equal([BottomNavigationItem.Tasks, BottomNavigationItem.Appointments, BottomNavigationItem.Lists, BottomNavigationItem.Games], store.Service.Current);
        Assert.Equal(["Tagebuch", "Telefon", "Kontakte"], editor.Addable.Select(i => i.Title));
    }

    [Fact]
    public void Editor_MovesEntries_AndResets()
    {
        var store = new Issue98BottomNavigationTests.Store();
        var editor = CreateEditor(store);

        editor.Chosen[2].MoveUpCommand.Execute(null);
        Assert.Equal(["Aufgaben", "Listen", "Termine", "Telefon"], editor.Chosen.Select(i => i.Title));

        editor.ResetCommand.Execute(null);
        Assert.Equal(DefaultItems, store.Service.Current);
        Assert.False(editor.IsCustom);
    }

    [Fact]
    public void Editor_CanEmptyTheBar_AndShowsThat()
    {
        var store = new Issue98BottomNavigationTests.Store();
        var editor = CreateEditor(store);

        foreach (var item in editor.Chosen.ToList())
        {
            item.RemoveCommand.Execute(null);
        }

        Assert.True(editor.IsEmpty);
        Assert.Empty(store.Service.Current);
        Assert.Equal(7, editor.Addable.Count);
    }

    [Fact]
    public void Startup_RegistersTheServiceTheEditorAndThePhonePage()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Contains("AddSingleton<IBottomNavigationService, PreferencesBottomNavigationService>", program, StringComparison.Ordinal);
        Assert.Contains("AddTransient<BottomNavigationEditorViewModel>", program, StringComparison.Ordinal);
        Assert.Contains("AddTransient<PhonePage>", program, StringComparison.Ordinal);
    }

    private static BottomNavigationEditorViewModel CreateEditor(Issue98BottomNavigationTests.Store store) =>
        new(store.Service, NullLogger<BottomNavigationEditorViewModel>.Instance);

    private static readonly BottomNavigationItem[] DefaultItems =
        [BottomNavigationItem.Tasks, BottomNavigationItem.Appointments, BottomNavigationItem.Lists, BottomNavigationItem.Phone];
}
