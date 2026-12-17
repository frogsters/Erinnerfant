using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Creates, edits and deletes one contact of the address book from the phone page (issue #97). No admin PIN is needed;
/// deleting asks for confirmation.
/// </summary>
public sealed partial class PhoneContactEditViewModel : ViewModelBase
{
    /// <summary>Navigation parameter carrying the lookup key of the contact.</summary>
    public const string ContactIdParameter = "phonebookContactId";

    private readonly IPhonebookService _phonebook;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private string? _contactId;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(CanDelete))]
    private bool isNew = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneContactEditViewModel"/> class.
    /// </summary>
    public PhoneContactEditViewModel(
        IPhonebookService phonebook,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<PhoneContactEditViewModel> logger)
        : base(logger)
    {
        _phonebook = phonebook;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Gets the page title.</summary>
    public string Title => IsNew ? AppResources.PhoneContactNewTitle : AppResources.PhoneContactEditTitle;

    /// <summary>Gets a value indicating whether the contact can be deleted, i.e. it is stored already.</summary>
    public bool CanDelete => !IsNew;

    /// <summary>Gets the phone number fields; there is always at least one.</summary>
    public ObservableCollection<PhoneNumberFieldViewModel> Numbers { get; } = new();

    /// <summary>Creates the navigation parameters that open a contact, or a new one for <c>null</c>.</summary>
    public static IDictionary<string, object> CreateParameters(string? contactId) => contactId is null
        ? new Dictionary<string, object>()
        : new Dictionary<string, object> { [ContactIdParameter] = contactId };

    /// <summary>Chooses the contact to edit, or a new one for <c>null</c>; takes effect on the next load.</summary>
    public void Initialize(string? contactId) => _contactId = string.IsNullOrEmpty(contactId) ? null : contactId;

    /// <summary>Loads the contact, or prepares an empty one; returns to the phonebook if the contact no longer exists.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        Numbers.Clear();
        if (_contactId is not { } id)
        {
            IsNew = true;
            Name = string.Empty;
            AddNumber();
            return;
        }

        var details = await _phonebook.GetDetailsAsync(id);
        if (details is null)
        {
            Logger.LogWarning("Phonebook contact to edit does not exist any more");
            await _dialogs.AlertAsync(AppResources.PhoneContactEditTitle, AppResources.PhoneContactNotFound, AppResources.CommonClose);
            await _navigation.GoBackAsync();
            return;
        }

        IsNew = false;
        Name = details.DisplayName;
        foreach (var number in details.Numbers)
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
        var draft = new PhonebookContactDraft(
            Name,
            Numbers.Where(n => !string.IsNullOrWhiteSpace(n.Number))
                .Select(n => new PhonebookNumberDraft(n.DataId, n.Number))
                .ToList());
        var result = await _phonebook.SaveAsync(_contactId, draft);
        if (result.Succeeded)
        {
            await _navigation.GoBackAsync();
            return;
        }

        ErrorMessage = result.Status switch
        {
            PhonebookChangeStatus.Invalid => DescribeError(result.Error),
            PhonebookChangeStatus.PermissionDenied => AppResources.PhoneContactPermissionDenied,
            PhonebookChangeStatus.NotFound => AppResources.PhoneContactNotFound,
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

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PhoneContactDeleteTitle,
            string.Format(AppResources.PhoneContactDeleteMessageFormat, Name),
            AppResources.PhoneContactDeleteConfirm,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        var status = await _phonebook.DeleteAsync(id);
        switch (status)
        {
            case PhonebookChangeStatus.Done:
            case PhonebookChangeStatus.NotFound:
                await _navigation.GoBackAsync();
                break;
            case PhonebookChangeStatus.PermissionDenied:
                ErrorMessage = AppResources.PhoneContactPermissionDenied;
                break;
            default:
                ErrorMessage = AppResources.PhoneContactDeleteFailed;
                break;
        }
    });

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
