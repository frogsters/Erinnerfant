using Erinnerfant.Services.Gamification;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Demo;

/// <summary>Default in-memory <see cref="IDemoMoodOverride"/>.</summary>
public sealed class DemoMoodOverride : IDemoMoodOverride
{
    private readonly object _gate = new();
    private readonly ILogger<DemoMoodOverride> _logger;
    private TamagotchiMood? _mood;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoMoodOverride"/> class.
    /// </summary>
    public DemoMoodOverride(ILogger<DemoMoodOverride> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public TamagotchiMood? Mood
    {
        get
        {
            lock (_gate)
            {
                return _mood;
            }
        }
    }

    /// <inheritdoc />
    public bool IsActive => Mood is not null;

    /// <inheritdoc />
    public void Set(TamagotchiMood? mood)
    {
        lock (_gate)
        {
            if (_mood == mood)
            {
                return;
            }

            _mood = mood;
        }

        _logger.LogInformation("Demo mood of the elephant: {Mood}", mood?.ToString() ?? "real operation");
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Reset() => Set(null);

    /// <inheritdoc />
    public TamagotchiStatus Apply(TamagotchiStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return Mood is { } mood && mood != status.Mood ? status with { Mood = mood } : status;
    }
}
