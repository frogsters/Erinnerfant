namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="VehicleEditViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class VehicleEditViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Initialize(query.TryGetValue(VehicleIdParameter, out var value) && value is Guid id ? id : null);
}
