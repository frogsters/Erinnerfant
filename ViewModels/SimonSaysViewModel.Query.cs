namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="SimonSaysViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class SimonSaysViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Initialize(query.TryGetValue(LevelParameter, out var value) && value is int level ? level : null);
}
