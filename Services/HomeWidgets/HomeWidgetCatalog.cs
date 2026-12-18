using Erinnerfant.Models.HomeWidgets;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="IHomeWidgetCatalog"/> backed by DI-registered <see cref="IHomeWidgetProvider"/> instances.
/// </summary>
public sealed class HomeWidgetCatalog : IHomeWidgetCatalog
{
    private readonly Dictionary<string, IHomeWidgetProvider> _byKey;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetCatalog"/> class.
    /// </summary>
    public HomeWidgetCatalog(IEnumerable<IHomeWidgetProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        var list = providers.ToList();
        _byKey = new Dictionary<string, IHomeWidgetProvider>(StringComparer.Ordinal);
        var ordered = new List<IHomeWidgetProvider>(list.Count);
        foreach (var provider in list)
        {
            if (_byKey.TryAdd(provider.Descriptor.TypeKey, provider))
            {
                ordered.Add(provider);
            }
        }

        Providers = ordered.AsReadOnly();
        Descriptors = ordered.Select(p => p.Descriptor).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public IReadOnlyList<IHomeWidgetProvider> Providers { get; }

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetDescriptor> Descriptors { get; }

    /// <inheritdoc />
    public IHomeWidgetProvider? FindProvider(string typeKey) =>
        string.IsNullOrWhiteSpace(typeKey) ? null : _byKey.GetValueOrDefault(typeKey);
}
