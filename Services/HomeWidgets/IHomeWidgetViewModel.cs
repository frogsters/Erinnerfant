using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Runtime view model of a single start-page widget instance (issue #149).
/// </summary>
public interface IHomeWidgetViewModel
{
    /// <summary>Gets the identifier of the backing <see cref="HomeWidgetInstance"/>.</summary>
    Guid InstanceId { get; }

    /// <summary>Gets the widget type key.</summary>
    string TypeKey { get; }

    /// <summary>Gets the configured size of this instance.</summary>
    HomeWidgetSize Size { get; }

    /// <summary>Gets a value indicating whether the widget currently has content to show.</summary>
    bool IsVisible { get; }

    /// <summary>Refreshes the widget's content lazily in the background.</summary>
    Task RefreshAsync(CancellationToken ct = default);

    /// <summary>Starts periodic timers while the start page is visible.</summary>
    void Activate();

    /// <summary>Stops periodic timers when the start page is left.</summary>
    void Deactivate();
}
