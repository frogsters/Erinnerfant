using Erinnerfant.Services.Kiosk;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// <see cref="IExternalAppPolicy"/> that forbids other apps while <see cref="IKioskService.IsActive"/>. Android reports no
/// event when the pinning starts or ends, so changes are picked up from <see cref="IKioskStatusService.Changed"/>, which
/// the foreground poll raises as soon as the shown kiosk state differs.
/// </summary>
public sealed class KioskExternalAppPolicy : IExternalAppPolicy
{
    private readonly IKioskService _kiosk;
    private readonly object _lock = new();
    private bool _lastAllowed;

    /// <summary>
    /// Initializes a new instance of the <see cref="KioskExternalAppPolicy"/> class.
    /// </summary>
    /// <remarks>The policy lives as long as the app, so the subscription to the status service does not outlive it.</remarks>
    public KioskExternalAppPolicy(IKioskService kiosk, IKioskStatusService status)
    {
        _kiosk = kiosk;
        _lastAllowed = !kiosk.IsActive;
        status.Changed += OnStatusChanged;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool AreExternalAppsAllowed
    {
        get
        {
            // Remembering what a reader saw keeps Changed in step with every view that read the state.
            var allowed = !_kiosk.IsActive;
            lock (_lock)
            {
                _lastAllowed = allowed;
            }

            return allowed;
        }
    }

    private void OnStatusChanged(object? sender, EventArgs e)
    {
        var allowed = !_kiosk.IsActive;
        lock (_lock)
        {
            if (allowed == _lastAllowed)
            {
                return;
            }

            _lastAllowed = allowed;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
