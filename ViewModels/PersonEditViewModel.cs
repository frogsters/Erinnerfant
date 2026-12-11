using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model adding, editing or deleting one person and choosing the role.
/// </summary>
public partial class PersonEditViewModel : ViewModelBase, IQueryAttributable
{
    private const string PersonIdParameter = "personId";

    private readonly IPersonRepository _people;
    private readonly IAdminSessionService _adminSession;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _personId;
    private Person? _person;
    private PersonRole _role = PersonRole.User;

    [ObservableProperty]
    private string title = AppResources.PersonEditNewTitle;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string relationship = string.Empty;

    [ObservableProperty]
    private bool isPrimaryUser;

    [ObservableProperty]
    private bool canDelete;

    [ObservableProperty]
    private ChoiceGroupViewModel roleGroup;

    /// <summary>
    /// Initializes a new instance of the <see cref="PersonEditViewModel"/> class.
    /// </summary>
    public PersonEditViewModel(
        IPersonRepository people,
        IAdminSessionService adminSession,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<PersonEditViewModel> logger)
        : base(logger)
    {
        _people = people;
        _adminSession = adminSession;
        _navigation = navigation;
        _dialogs = dialogs;
        roleGroup = CreateRoleGroup(_role);
    }

    /// <summary>Creates the navigation parameters that open a person, or a new one for <c>null</c>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid? personId)
    {
        var parameters = new Dictionary<string, object>();
        if (personId is { } id)
        {
            parameters[PersonIdParameter] = id;
        }

        return parameters;
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _personId = query.TryGetValue(PersonIdParameter, out var value) && value is Guid id ? id : null;
    }

    /// <summary>Loads the person to edit.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!await EnsureAdminAsync() || _personId is not { } id)
        {
            return;
        }

        _person = await _people.GetPersonAsync(id);
        if (_person is null)
        {
            Logger.LogWarning("Person {PersonId} not found", id);
            await _navigation.GoBackAsync();
            return;
        }

        Title = AppResources.PersonEditTitle;
        Name = _person.Name;
        Relationship = _person.Relationship ?? string.Empty;
        IsPrimaryUser = _person.IsPrimaryUser;
        CanDelete = !_person.IsPrimaryUser;
        _role = _person.Role;
        RoleGroup = CreateRoleGroup(_role);
    });

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        if (!await EnsureAdminAsync())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = AppResources.PersonNameRequired;
            return;
        }

        var person = _person ?? new Person { Id = Guid.NewGuid() };
        person.Name = Name.Trim();
        person.Relationship = string.IsNullOrWhiteSpace(Relationship) ? null : Relationship.Trim();
        person.Role = _role;

        await _people.SavePersonAsync(person);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task DeleteAsync() => RunSafeAsync(async () =>
    {
        if (!await EnsureAdminAsync() || _person is null || _person.IsPrimaryUser)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PersonDeleteConfirmTitle,
            string.Format(AppResources.PersonDeleteConfirmMessage, _person.Name),
            AppResources.PersonDeleteConfirmButton,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _people.DeletePersonAsync(_person.Id);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();

    private ChoiceGroupViewModel CreateRoleGroup(PersonRole selected) => new(
        AppResources.PersonRoleTitle,
        selected,
        new Choice[]
        {
            new(PersonCardViewModel.RoleTitle(PersonRole.User), PersonRole.User),
            new(PersonCardViewModel.RoleTitle(PersonRole.Admin), PersonRole.Admin)
        },
        value => _role = (PersonRole)value);

    /// <summary>Leaves the page if the admin tier is locked, as a second line of defense behind the route guard.</summary>
    private async Task<bool> EnsureAdminAsync()
    {
        if (_adminSession.IsAdminUnlocked)
        {
            return true;
        }

        Logger.LogWarning("Person editing refused: admin tier is locked");
        await _navigation.GoBackAsync();
        return false;
    }
}
