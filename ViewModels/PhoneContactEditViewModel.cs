using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Editor of the contacts page for the user without the admin PIN (issues #97, #119), open only while the admin allows editing.
/// A new contact needs a group: it is written to the device address book and stored as Erinnerfant contact in that group. An
/// Erinnerfant contact keeps a group; another address book entry may get one, which makes it an Erinnerfant contact.
/// </summary>
public sealed partial class PhoneContactEditViewModel : ViewModelBase
{
    /// <summary>Navigation parameter with the address book id of the contact; missing for a new contact.</summary>
    public const string ContactIdParameter = "phonebookContactId";

    /// <summary>Choice value standing for "no group", since choice values cannot be <c>null</c>.</summary>
    private static readonly object NoGroup = new();

    /// <summary>Choice value while nothing is chosen yet, so no option is marked.</summary>
    private static readonly object Unchosen = new();

    private readonly IContactBookService _book;
    private readonly ISettingsService _settings;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private string? _contactId;
    private bool _isAppContact;
    private ContactGroup? _group;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(CanDelete))]
    private bool isNew = true;

    [ObservableProperty]
    private ChoiceGroupViewModel? groupChoices;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneContactEditViewModel"/> class.
    /// </summary>
    public PhoneContactEditViewModel(
        IContactBookService book,
        ISettingsService settings,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<PhoneContactEditViewModel> logger)
        : base(logger)
    {
        _book = book;
        _settings = settings;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Gets the page title.</summary>
    public string Title => IsNew ? AppResources.PhoneContactNewTitle : AppResources.PhoneContactEditTitle;

    /// <summary>Gets a value indicating whether the contact can be deleted.</summary>
    public bool CanDelete => !IsNew;

    /// <summary>Gets the number fields.</summary>
    public ObservableCollection<PhoneNumberFieldViewModel> Numbers { get; } = new();

    /// <summary>Gets the navigation parameters that open the editor for a contact, or for a new one with <c>null</c>.</summary>
    public static IDictionary<string, object> CreateParameters(string? contactId) => contactId is null
        ? new Dictionary<string, object>()
        : new Dictionary<string, object> { [ContactIdParameter] = contactId };

    /// <summary>Sets the contact to edit, or <c>null</c> for a new one; called with the navigation parameters.</summary>
    public void Initialize(string? contactId) => _contactId = string.IsNullOrEmpty(contactId) ? null : contactId;

    /// <summary>Shows the contact, or empty fields for a new one; leaves again if editing is not allowed.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!_settings.Current.AllowContactEditing)
        {
            Logger.LogWarning("Contact editor opened while editing is not allowed");
            await _navigation.GoBackAsync();
            return;
        }

        Numbers.Clear();
        if (_contactId is not { } id)
        {
            IsNew = true;
            Name = string.Empty;
            _isAppContact = false;
            _group = null;
            GroupChoices = CreateGroupChoices();
            AddNumber();
            return;
        }

        var details = await _book.GetDetailsAsync(id);
        if (details is null)
        {
            Logger.LogWarning("Contact to edit does not exist any more");
            await _dialogs.AlertAsync(AppResources.PhoneContactEditTitle, AppResources.PhoneContactNotFound, AppResources.CommonClose);
            await _navigation.GoBackAsync();
            return;
        }

        IsNew = false;
        Name = details.Contact.DisplayName;
        _isAppContact = details.IsAppContact;
        _group = details.Group;
        GroupChoices = CreateGroupChoices();
        foreach (var number in details.Contact.Numbers)
        {
            Numbers.Add(new PhoneNumberFieldViewModel(number.DataId, number.Number, Remove));
        }

        if (Numbers.Count == 0)
        {
            AddNumber();
        }
    });

    [RelayCommand]
    private void AddNumber() => Numbers.Add(new PhoneNumberFieldViewModel(null, string.Empty, Remove));

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        var draft = new ContactBookDraft(
            Name,
            Numbers.Where(n => !string.IsNullOrWhiteSpace(n.Number))
                .Select(n => new PhonebookNumberDraft(n.DataId, n.Number))
                .ToList(),
            _group);
        var result = await _book.SaveAsync(_contactId, draft);
        if (result.Succeeded)
        {
            await _navigation.GoBackAsync();
            return;
        }

        if (result.DeviceContactId is { } savedId)
        {
            // The address book already has the contact: saving again changes it instead of adding it twice.
            _contactId = savedId;
            IsNew = false;
        }

        ErrorMessage = result.Status switch
        {
            ContactBookChangeStatus.Invalid => DescribeError(result.Error),
            ContactBookChangeStatus.GroupMissing => AppResources.PhoneContactGroupMissing,
            ContactBookChangeStatus.PermissionDenied => AppResources.PhoneContactPermissionDenied,
            ContactBookChangeStatus.NotFound => AppResources.PhoneContactNotFound,
            _ => AppResources.PhoneContactSaveFailed
        };
    });

    [RelayCommand]
    private Task DeleteAsync() => RunSafeAsync(async () =>
    {
        if (_contactId is not { } id)
        {
            return;
        }

        var message = _isAppContact ? AppResources.PhoneContactDeleteAppContactMessageFormat : AppResources.PhoneContactDeleteMessageFormat;
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PhoneContactDeleteTitle,
            string.Format(message, Name),
            AppResources.PhoneContactDeleteConfirm,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        switch (await _book.DeleteAsync(id))
        {
            case ContactBookChangeStatus.Done:
            case ContactBookChangeStatus.NotFound:
                await _navigation.GoBackAsync();
                break;
            case ContactBookChangeStatus.Protected:
                await _dialogs.AlertAsync(
                    AppResources.PhoneContactDeleteTitle,
                    string.Format(AppResources.PhoneContactEmergencyProtectedFormat, Name),
                    AppResources.CommonClose);
                break;
            case ContactBookChangeStatus.PermissionDenied:
                ErrorMessage = AppResources.PhoneContactPermissionDenied;
                break;
            default:
                ErrorMessage = AppResources.PhoneContactDeleteFailed;
                break;
        }
    });

    /// <summary>
    /// The groups to choose from: a new contact starts without a choice and must get one; another address book entry may also
    /// stay without group; an Erinnerfant contact keeps one.
    /// </summary>
    private ChoiceGroupViewModel CreateGroupChoices()
    {
        var choices = ContactPresentation.Groups.Select(g => new Choice(ContactPresentation.GetGroupTitle(g), g)).ToList();
        var canStayWithoutGroup = !IsNew && !_isAppContact;
        if (canStayWithoutGroup)
        {
            choices.Add(new Choice(AppResources.PhoneContactNoGroup, NoGroup));
        }

        object selected = _group is { } group ? group : canStayWithoutGroup ? NoGroup : Unchosen;
        return new ChoiceGroupViewModel(
            AppResources.PhoneContactGroupLabel,
            selected,
            choices,
            value => _group = value as ContactGroup?,
            canStayWithoutGroup ? AppResources.PhoneContactGroupOptionalHint : AppResources.PhoneContactGroupRequiredHint);
    }

    private static string DescribeError(PhonebookDraftError error) => error switch
    {
        PhonebookDraftError.NameMissing => AppResources.PhoneContactNameMissing,
        PhonebookDraftError.NumberMissing => AppResources.PhoneContactNumberMissing,
        PhonebookDraftError.NumberInvalid => AppResources.PhoneContactNumberInvalid,
        _ => AppResources.PhoneContactSaveFailed
    };

    private void Remove(PhoneNumberFieldViewModel field)
    {
        Numbers.Remove(field);
        if (Numbers.Count == 0)
        {
            AddNumber();
        }
    }
}
