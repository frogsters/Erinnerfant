namespace Erinnerfant.Services.Lists;

/// <summary>
/// Navigation parameters of the list detail page, shared by every place that opens a list.
/// </summary>
public static class ListNavigation
{
    /// <summary>Name of the parameter carrying the id of the list to show.</summary>
    public const string ListIdParameter = "listId";

    /// <summary>Creates the parameters opening the list <paramref name="listId"/> on <see cref="Routes.ListDetail"/>.</summary>
    public static IDictionary<string, object> CreateDetailParameters(Guid listId) =>
        new Dictionary<string, object> { [ListIdParameter] = listId };
}
