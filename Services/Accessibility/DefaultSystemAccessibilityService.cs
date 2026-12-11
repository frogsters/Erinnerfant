namespace Erinnerfant.Services.Accessibility;

/// <summary>
/// <see cref="ISystemAccessibilityService"/> for platforms whose system preferences are applied natively
/// and need no adjustment by the app.
/// </summary>
public sealed class DefaultSystemAccessibilityService : ISystemAccessibilityService
{
    /// <inheritdoc />
    public event EventHandler<SystemAccessibilityState>? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public SystemAccessibilityState Current => SystemAccessibilityState.Default;

    /// <inheritdoc />
    public void Refresh()
    {
    }
}
