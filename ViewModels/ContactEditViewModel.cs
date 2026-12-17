using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model assigning one contact to a social group and rating its importance with an
/// icon; contacts no longer in the address book can be deleted for good here.
/// </summary>
public partial class ContactEditViewModel : AdminViewModelBase, IQueryAttributable
{
    private const string ContactIdParameter = "contactId";

    /// <summary>Choice value standing for "no group", since choice values cannot be <c>null</c>.</summary>
    private static readonly object NoGroup = new();

    private readonly IContactService _contacts;
    private readonly IContactFavoritesService _favorites;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _contactId;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string phoneNumbersText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEmail))]
    private string? email;

    [ObservableProperty]
    private bool isInactive;

    [ObservableProperty]
    private ChoiceGroupViewModel? groupChoices;

    [ObservableProperty]
    private ChoiceGroupViewModel? importanceChoices;

    [ObservableProperty]
    private ChoiceGroupViewModel? favoriteChoices;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactEditViewModel"/> class.
    /// </summary>
    public ContactEditViewModel(
        IContactService contacts,
        IContactFavoritesService favorites,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<ContactEditViewModel> logger)
        : base(adminSession, logger)
    {
        _contacts = contacts;
        _favorites = favorites;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Gets a value indicating whether an e-mail address is shown.</summary>
    public bool HasEmail => !string.IsNullOrEmpty(Email);

    /// <summary>Creates the navigation parameters that open a contact.</summary>
    public static IDictionary<string, object> CreateParameters(Guid contactId) =>
        new Dictionary<string, object> { [ContactIdParameter] = contactId };

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _contactId = query.TryGetValue(ContactIdParameter, out var value) && value is Guid id ? id : null;
    }

    /// <summary>Loads the contact; returns to the list if it no longer exists.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        var details = _contactId is { } id ? await _contacts.GetContactAsync(id) : null;
        if (details is null)
        {
            Logger.LogWarning("Contact {ContactId} to edit does not exist", _contactId);
            await _navigation.GoBackAsync();
            return;
        }

        await _favorites.EnsureMigratedAsync();
        var contact = details.Contact;
        Name = contact.DisplayName;
        Email = contact.Email;
        IsInactive = !contact.IsActive;
        PhoneNumbersText = details.PhoneNumbers.Count > 0
            ? string.Join(Environment.NewLine, details.PhoneNumbers.Select(p => p.Number))
            : AppResources.ContactEditNoPhoneNumbers;
        GroupChoices = CreateGroupChoices(contact.Id, contact.Group);
        ImportanceChoices = CreateImportanceChoices(contact.Id, contact.Importance);
        FavoriteChoices = CreateFavoriteChoices(contact.Id);
    });

    [RelayCommand]
    private Task DeleteAsync() => RunAdminAsync(async () =>
    {
        if (_contactId is not { } id)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.ContactDeleteTitle,
            string.Format(AppResources.ContactDeleteMessageFormat, Name),
            AppResources.ContactDeleteButton,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _contacts.DeleteContactAsync(id);
        await _navigation.GoBackAsync();
    });

    private ChoiceGroupViewModel CreateGroupChoices(Guid contactId, ContactGroup? selected) => new(
        AppResources.ContactEditGroupTitle,
        (object?)selected ?? NoGroup,
        ContactPresentation.Groups
            .Select(g => new Choice(ContactPresentation.GetGroupTitle(g), g))
            .Append(new Choice(ContactPresentation.GetGroupTitle(null), NoGroup)),
        value => _ = RunAdminAsync(() => _contacts.SetGroupAsync(contactId, value as ContactGroup?), nameof(ContactGroup)));

    /// <summary>Whether the contact is a favorite, which alone puts it on the start page (issue #119).</summary>
    private ChoiceGroupViewModel CreateFavoriteChoices(Guid contactId) => new(
        AppResources.ContactEditFavoriteTitle,
        _favorites.IsFavorite(contactId),
        [new Choice(AppResources.ContactEditFavoriteYes, true), new Choice(AppResources.ContactEditFavoriteNo, false)],
        value => _ = RunAdminAsync(
            () =>
            {
                _favorites.SetFavorite(contactId, (bool)value);
                return Task.CompletedTask;
            },
            nameof(IContactFavoritesService.SetFavorite)),
        AppResources.ContactEditFavoriteHint);

    private ChoiceGroupViewModel CreateImportanceChoices(Guid contactId, ContactImportance selected) => new(
        AppResources.ContactEditImportanceTitle,
        selected,
        ContactPresentation.Importances.Select(i => new Choice(
            ContactPresentation.GetImportanceName(i),
            i,
            ContactPresentation.GetImportanceChoiceGlyph(i))),
        value => _ = RunAdminAsync(() => _contacts.SetImportanceAsync(contactId, (ContactImportance)value), nameof(ContactImportance)),
        AppResources.ContactEditImportanceHint);
}
