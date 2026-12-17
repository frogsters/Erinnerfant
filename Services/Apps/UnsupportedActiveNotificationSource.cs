namespace Erinnerfant.Services.Apps;

/// <summary><see cref="IActiveNotificationSource"/> for platforms that cannot read the notifications of other apps; always empty.</summary>
public sealed class UnsupportedActiveNotificationSource : IActiveNotificationSource
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public bool IsConnected => false;

    /// <inheritdoc />
    public IReadOnlyList<ActiveNotification> Notifications => [];

    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public void OpenAccessSettings()
    {
    }
}
