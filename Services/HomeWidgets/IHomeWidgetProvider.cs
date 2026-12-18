using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Describes one widget type offered by an internal app (issue #149).
/// </summary>
public interface IHomeWidgetProvider
{
    /// <summary>Gets static metadata for this widget type.</summary>
    HomeWidgetDescriptor Descriptor { get; }

    /// <summary>Gets caregiver-editable options exposed by this widget type.</summary>
    IReadOnlyList<HomeWidgetOption> Options { get; }

    /// <summary>Evaluates whether <paramref name="instance"/> can currently show content.</summary>
    Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default);

    /// <summary>Creates the runtime view model for <paramref name="instance"/>.</summary>
    IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance);
}
