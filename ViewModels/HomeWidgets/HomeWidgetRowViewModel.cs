namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One horizontal row of dynamic start-page widgets rendered by <c>HomeWidgetHost</c> (issue #149).
/// Holds either one full-width widget or two paired small widgets side by side.
/// </summary>
public sealed class HomeWidgetRowViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetRowViewModel"/> class.
    /// </summary>
    public HomeWidgetRowViewModel(HomeWidgetCardViewModel first, HomeWidgetCardViewModel? second = null)
    {
        First = first ?? throw new ArgumentNullException(nameof(first));
        Second = second;
    }

    /// <summary>Gets the primary (or sole) widget in this row.</summary>
    public HomeWidgetCardViewModel First { get; }

    /// <summary>Gets the optional second small widget in this row.</summary>
    public HomeWidgetCardViewModel? Second { get; }

    /// <summary>Gets a value indicating whether two small widgets share this row side by side.</summary>
    public bool IsPaired => Second is not null;

    /// <summary>Gets a value indicating whether this row displays a single full-width widget.</summary>
    public bool IsSingle => Second is null;
}
