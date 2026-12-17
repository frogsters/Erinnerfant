namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="ListDetailViewModel"/>, kept apart to keep the rest MAUI-free.</summary>
public partial class ListDetailViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ListIdParameter, out var value) && value is Guid listId)
        {
            Initialize(listId);
        }
    }
}
