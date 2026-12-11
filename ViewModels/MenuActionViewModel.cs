using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>One entry of an anchored context menu on the start page (issue #29).</summary>
public sealed class MenuActionViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MenuActionViewModel"/> class.
    /// </summary>
    /// <param name="title">The German caption.</param>
    /// <param name="glyph">The icon glyph shown before the caption.</param>
    /// <param name="run">Runs the action; the menu is already closed.</param>
    public MenuActionViewModel(string title, string glyph, Func<Task> run)
    {
        ArgumentNullException.ThrowIfNull(run);
        Title = title;
        Glyph = glyph;
        Command = new AsyncRelayCommand(run);
    }

    /// <summary>Gets the caption.</summary>
    public string Title { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the command running the action.</summary>
    public ICommand Command { get; }
}
