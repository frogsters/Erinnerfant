using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contact search of the start page settings (issue #42): an overlay in which one of hundreds of contacts is found
/// by name, group or phone number and added to or removed from the start page.
/// </summary>
public sealed partial class DashboardContactPickerViewModel : ObservableObject
{
    private IReadOnlyList<ContactPickerItemViewModel> _contacts = [];

    [ObservableProperty]
    private bool isOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearchText))]
    private string searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoResults))]
    private IReadOnlyList<ContactPickerItemViewModel> results = [];

    [ObservableProperty]
    private bool hasMoreResults;

    /// <summary>Gets all contacts the search runs over, in display order.</summary>
    public IReadOnlyList<ContactPickerItemViewModel> AllContacts => _contacts;

    /// <summary>Gets a value indicating whether the search field holds text, i.e. the clear button is shown.</summary>
    public bool HasSearchText => SearchText.Length > 0;

    /// <summary>Gets a value indicating whether no contact matches the search.</summary>
    public bool HasNoResults => Results.Count == 0;

    /// <summary>Sets the contacts to search, in display order, and shows the first matches.</summary>
    public void SetContacts(IReadOnlyList<ContactPickerItemViewModel> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        _contacts = contacts;
        Refresh();
    }

    /// <summary>Opens the search with an empty search field.</summary>
    [RelayCommand]
    private void Open()
    {
        SearchText = string.Empty;
        Refresh();
        IsOpen = true;
    }

    /// <summary>Closes the search; the choice was saved with every change.</summary>
    [RelayCommand]
    private void Close() => IsOpen = false;

    /// <summary>Clears the search field.</summary>
    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

    partial void OnSearchTextChanged(string value) => Refresh();

    private void Refresh()
    {
        var found = ContactPickerSearch.Find(_contacts, SearchText);
        Results = found.Contacts;
        HasMoreResults = found.HasMore;
    }
}
