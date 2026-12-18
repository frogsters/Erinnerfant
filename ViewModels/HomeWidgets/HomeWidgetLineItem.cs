using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One tappable list line inside a start-page widget card (for example a headline, recent call, task or diary entry).
/// </summary>
public sealed class HomeWidgetLineItem
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetLineItem"/> class.
    /// </summary>
    public HomeWidgetLineItem(
        string glyph,
        string text,
        string? detail = null,
        IAsyncRelayCommand? tapCommand = null)
    {
        Glyph = glyph;
        Text = text;
        Detail = detail ?? string.Empty;
        TapCommand = tapCommand;
    }

    /// <summary>Gets the Material Icons glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the primary text.</summary>
    public string Text { get; }

    /// <summary>Gets the optional secondary detail (for example a timestamp or source name).</summary>
    public string Detail { get; }

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is non-empty.</summary>
    public bool HasDetail => !string.IsNullOrWhiteSpace(Detail);

    /// <summary>Gets the optional tap command.</summary>
    public IAsyncRelayCommand? TapCommand { get; }
}
