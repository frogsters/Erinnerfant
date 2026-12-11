using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Demo;

/// <summary>
/// Default <see cref="IDemoHintCycler"/>. Demo hints are cards of their own type <see cref="ProactiveCardType.Demo"/>, so
/// switching the demo mode off retires them without touching any real card.
/// </summary>
public sealed class DemoHintCycler : IDemoHintCycler, IDisposable
{
    private static readonly string[] Samples = [AppResources.DemoHintText1, AppResources.DemoHintText2, AppResources.DemoHintText3];

    private readonly IDemoModeService _demo;
    private readonly ICardService _cards;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoHintCycler> _logger;
    private readonly object _gate = new();
    private readonly string _session = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
    private ITimer? _timer;
    private DateTimeOffset _startedUtc;
    private int _isTicking;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoHintCycler"/> class.
    /// </summary>
    public DemoHintCycler(IDemoModeService demo, ICardService cards, TimeProvider timeProvider, ILogger<DemoHintCycler> logger)
    {
        _demo = demo;
        _cards = cards;
        _timeProvider = timeProvider;
        _logger = logger;
        _startedUtc = timeProvider.GetUtcNow();
        _demo.Changed += OnDemoChanged;
    }

    /// <inheritdoc />
    public event EventHandler? Pulse;

    /// <inheritdoc />
    public void Start()
    {
        lock (_gate)
        {
            if (_timer is not null)
            {
                return;
            }

            _startedUtc = _timeProvider.GetUtcNow();
            _timer = _timeProvider.CreateTimer(_ => _ = TickAsync(), null, TimeSpan.Zero, DemoModeTimings.PulseInterval);
        }
    }

    /// <inheritdoc />
    public void Stop()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Stop();
        _demo.Changed -= OnDemoChanged;
    }

    /// <summary>Runs one pulse: shows or retires the demo hint of the current slot.</summary>
    public async Task TickAsync()
    {
        if (Interlocked.Exchange(ref _isTicking, 1) == 1)
        {
            return;
        }

        try
        {
            if (!_demo.IsEnabled)
            {
                await RetireAllAsync().ConfigureAwait(false);
                return;
            }

            var slot = DemoHintSchedule.At(_timeProvider.GetUtcNow() - _startedUtc);
            var key = string.Create(CultureInfo.InvariantCulture, $"demo:{_session}:{slot.Index}");
            await _cards.RetireAsync(ProactiveCardType.Demo, slot.IsVisible ? [key] : []).ConfigureAwait(false);
            if (slot.IsVisible && await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false) is null)
            {
                await _cards.PublishAsync(CreateCard(key, slot.Index)).ConfigureAwait(false);
            }

            Pulse?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The demo mode pulse failed");
        }
        finally
        {
            Volatile.Write(ref _isTicking, 0);
        }
    }

    private static ProactiveCard CreateCard(string key, long index) => new()
    {
        SourceKey = key,
        CardType = ProactiveCardType.Demo,
        Title = AppResources.DemoHintTitle,
        ShortText = Samples[(int)(index % Samples.Length)],
        IconGlyph = Icons.Notifications,
        Accent = ProactiveCardAccent.Primary,
        SecondaryActions = ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss
    };

    private async Task RetireAllAsync()
    {
        await _cards.RetireAsync(ProactiveCardType.Demo, []).ConfigureAwait(false);
    }

    private async void OnDemoChanged(object? sender, bool isEnabled)
    {
        try
        {
            if (!isEnabled)
            {
                // Back to real intervals right away: the demo hints disappear, real cards stay untouched.
                await RetireAllAsync().ConfigureAwait(false);
            }

            Pulse?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Switching the demo mode failed");
        }
    }
}
