using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// <see cref="IDashboardSectionOrderService"/> on top of a key/value store such as the platform preferences.
/// </summary>
public class DashboardSectionOrderService : IDashboardSectionOrderService
{
    private readonly Action<string, string?> _write;
    private readonly ILogger _logger;
    private IReadOnlyList<DashboardSection> _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardSectionOrderService"/> class.
    /// </summary>
    /// <param name="read">Returns the stored value of a key, or <c>null</c>.</param>
    /// <param name="write">Stores a value; <c>null</c> removes the key.</param>
    /// <param name="logger">Receives warnings about invalid stored values.</param>
    protected DashboardSectionOrderService(Func<string, string?> read, Action<string, string?> write, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(logger);
        _write = write;
        _logger = logger;
        _current = DashboardSectionOrder.Parse(read(DashboardSectionOrder.StorageKey), logger);
    }

    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<DashboardSection>>? Changed;

    /// <inheritdoc />
    public IReadOnlyList<DashboardSection> Current => _current;

    /// <inheritdoc />
    public bool IsCustom => !DashboardSectionOrder.IsDefault(_current);

    /// <inheritdoc />
    public void Save(IReadOnlyList<DashboardSection> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        Store(DashboardSectionOrder.Normalize(order), DashboardSectionOrder.Format(order));
    }

    /// <inheritdoc />
    public void Reset() => Store(DashboardSectionOrder.Default, null);

    private void Store(IReadOnlyList<DashboardSection> order, string? value)
    {
        _write(DashboardSectionOrder.StorageKey, value);
        _current = order;
        _logger.LogInformation("Start page section order saved: {Order}", string.Join(", ", order));
        Changed?.Invoke(this, order);
    }
}
