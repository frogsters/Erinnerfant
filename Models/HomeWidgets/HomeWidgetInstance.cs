using SQLite;

namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Persisted instance of a widget placed on the start page (issue #149).
/// </summary>
[Table("HomeWidgetInstance")]
public sealed class HomeWidgetInstance
{
    /// <summary>Gets or sets the unique instance identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the widget type key (see <see cref="HomeWidgetTypes"/>).</summary>
    [Indexed]
    public string TypeKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the zero-based order position on the start page.</summary>
    [Indexed]
    public int Position { get; set; }

    /// <summary>Gets or sets the display size.</summary>
    public HomeWidgetSize Size { get; set; } = HomeWidgetSize.Wide;

    /// <summary>Gets or sets a value indicating whether the widget is currently shown on the start page.</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Gets or sets the versioned JSON configuration specific to this widget instance.</summary>
    public string ConfigJson { get; set; } = "{}";

    /// <summary>Gets or sets the UTC timestamp of the last modification.</summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
