namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="PhoneContactEditViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public sealed partial class PhoneContactEditViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        Initialize(query.TryGetValue(ContactIdParameter, out var value) ? value as string : null);
}
