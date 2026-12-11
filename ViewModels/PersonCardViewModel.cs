using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One person in the people list of the security settings.
/// </summary>
public partial class PersonCardViewModel
{
    private readonly Func<Guid, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="PersonCardViewModel"/> class.
    /// </summary>
    /// <param name="person">The person shown.</param>
    /// <param name="open">Callback opening the person for editing.</param>
    public PersonCardViewModel(Person person, Func<Guid, Task> open)
    {
        ArgumentNullException.ThrowIfNull(person);
        Id = person.Id;
        Name = person.Name;
        var description = person.IsPrimaryUser ? AppResources.PersonPrimaryLabel : person.Relationship;
        var role = RoleTitle(person.Role);
        Detail = string.IsNullOrWhiteSpace(description) ? role : string.Format(AppResources.PersonDetailFormat, description, role);
        _open = open;
    }

    /// <summary>Gets the person's id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; }

    /// <summary>Gets the relationship (or primary-user hint) and the role.</summary>
    public string Detail { get; }

    /// <summary>Gets the localized caption of <paramref name="role"/>.</summary>
    public static string RoleTitle(PersonRole role) => role == PersonRole.Admin ? AppResources.RoleAdmin : AppResources.RoleUser;

    [RelayCommand]
    private Task OpenAsync() => _open(Id);
}
