namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="ContactEditViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class ContactEditViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Initialize(query.TryGetValue(ContactIdParameter, out var value) && value is Guid id ? id : null);
}
