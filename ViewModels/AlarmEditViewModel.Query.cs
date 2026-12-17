namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="AlarmEditViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class AlarmEditViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Initialize(query.TryGetValue(AlarmIdParameter, out var value) && value is Guid id ? id : null);
}
