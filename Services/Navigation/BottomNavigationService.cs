using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// <see cref="IBottomNavigationService"/> on top of a key/value store such as the platform preferences.
/// </summary>
public class BottomNavigationService : IBottomNavigationService
{
    private readonly Action<string, string?> _write;
    private readonly ILogger _logger;
    private IReadOnlyList<BottomNavigationItem> _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="BottomNavigationService"/> class.
    /// </summary>
    /// <param name="read">Returns the stored value of a key, or <c>null</c>.</param>
    /// <param name="write">Stores a value; <c>null</c> removes the key.</param>
    /// <param name="logger">Receives warnings about invalid stored values.</param>
    protected BottomNavigationService(Func<string, string?> read, Action<string, string?> write, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(logger);
        _write = write;
        _logger = logger;
        _current = BottomNavigationMenu.Parse(read(BottomNavigationMenu.StorageKey), logger);
    }

    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<BottomNavigationItem>>? Changed;

    /// <inheritdoc />
    public IReadOnlyList<BottomNavigationItem> Current => _current;

    /// <inheritdoc />
    public bool IsCustom => !BottomNavigationMenu.IsDefault(_current);

    /// <inheritdoc />
    public void Save(IReadOnlyList<BottomNavigationItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        Store(BottomNavigationMenu.Normalize(items), BottomNavigationMenu.Format(items));
    }

    /// <inheritdoc />
    public void Reset() => Store(BottomNavigationMenu.Default, null);

    private void Store(IReadOnlyList<BottomNavigationItem> items, string? value)
    {
        _write(BottomNavigationMenu.StorageKey, value);
        _current = items;
        _logger.LogInformation("Bottom navigation saved: {Items}", items.Count == 0 ? "(only start)" : string.Join(", ", items));
        Changed?.Invoke(this, items);
    }
}
