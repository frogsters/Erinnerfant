using Erinnerfant.Services.Clock;

namespace Erinnerfant.Tests;

/// <summary>An <see cref="ISystemClockMonitor"/> that tests raise by hand and that counts its subscribers.</summary>
internal sealed class FakeSystemClockMonitor : ISystemClockMonitor
{
    private EventHandler? _timeChanged;

    public event EventHandler? TimeChanged
    {
        add
        {
            _timeChanged += value;
            SubscriberCount++;
        }

        remove
        {
            _timeChanged -= value;
            SubscriberCount--;
        }
    }

    public int SubscriberCount { get; private set; }

    public void Raise() => _timeChanged?.Invoke(this, EventArgs.Empty);
}
