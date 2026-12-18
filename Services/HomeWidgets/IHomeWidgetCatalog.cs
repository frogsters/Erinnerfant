using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Collects all registered <see cref="IHomeWidgetProvider"/> implementations (issue #149).
/// </summary>
public interface IHomeWidgetCatalog
{
    /// <summary>Gets all registered widget providers in deterministic catalog order.</summary>
    IReadOnlyList<IHomeWidgetProvider> Providers { get; }

    /// <summary>Gets all widget descriptors.</summary>
    IReadOnlyList<HomeWidgetDescriptor> Descriptors { get; }

    /// <summary>Finds the provider for <paramref name="typeKey"/>, or <c>null</c> for unknown keys.</summary>
    IHomeWidgetProvider? FindProvider(string typeKey);
}
