using Erinnerfant.Models;

namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Holds the landscape the elephant is shown in (issue #79), so other pages can follow it (issue #87).
/// </summary>
public interface IElephantSceneState
{
    /// <summary>Gets the landscape shown behind the elephant.</summary>
    TamagotchiScene Scene { get; }

    /// <summary>Raised after <see cref="Scene"/> changed; may be raised on any thread.</summary>
    event EventHandler? Changed;

    /// <summary>Sets the landscape shown behind the elephant.</summary>
    /// <param name="scene">The landscape.</param>
    void SetScene(TamagotchiScene scene);
}

/// <inheritdoc />
public sealed class ElephantSceneState : IElephantSceneState
{
    private readonly object _gate = new();
    private TamagotchiScene _scene = TamagotchiScene.Meadow;

    /// <inheritdoc />
    public TamagotchiScene Scene
    {
        get
        {
            lock (_gate)
            {
                return _scene;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void SetScene(TamagotchiScene scene)
    {
        lock (_gate)
        {
            if (_scene == scene)
            {
                return;
            }

            _scene = scene;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
