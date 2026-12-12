using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One contact in the start page settings (issue #42): a row of the selected contacts and of the search results of the
/// contact picker. Both lists share the instances, so a change shows in both at once.
/// </summary>
public sealed partial class ContactPickerItemViewModel : ObservableObject, IContactSearchable
{
    private readonly Action<ContactPickerItemViewModel> _toggle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Glyph), nameof(AccessibleName))]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactPickerItemViewModel"/> class.
    /// </summary>
    /// <param name="id">Id of the contact.</param>
    /// <param name="title">The name shown.</param>
    /// <param name="detail">Second line: group and first phone number; empty if none.</param>
    /// <param name="searchText">Name, group and numbers searched by <see cref="ContactPickerSearch"/>.</param>
    /// <param name="phoneDigits">The digits of the numbers searched by <see cref="ContactPickerSearch"/>.</param>
    /// <param name="isSelected">Whether the contact is chosen for the start page.</param>
    /// <param name="toggle">Adds the contact to the choice or removes it.</param>
    public ContactPickerItemViewModel(
        Guid id,
        string title,
        string detail,
        string searchText,
        string phoneDigits,
        bool isSelected,
        Action<ContactPickerItemViewModel> toggle)
    {
        Id = id;
        Title = title;
        Detail = detail;
        SearchText = searchText;
        PhoneDigits = phoneDigits;
        this.isSelected = isSelected;
        _toggle = toggle;
    }

    /// <summary>Gets the id of the contact.</summary>
    public Guid Id { get; }

    /// <summary>Gets the name shown.</summary>
    public string Title { get; }

    /// <summary>Gets the second line; empty if none.</summary>
    public string Detail { get; }

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => Detail.Length > 0;

    /// <inheritdoc />
    public string SearchText { get; }

    /// <inheritdoc />
    public string PhoneDigits { get; }

    /// <summary>Gets the icon of the search result: a check mark for a chosen contact, a plus otherwise.</summary>
    public string Glyph => IsSelected ? Icons.Check : Icons.Add;

    /// <summary>Gets the text read by screen readers for a search result.</summary>
    public string AccessibleName => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        IsSelected ? AppResources.ContactPickerSelectedFormat : AppResources.ContactPickerNotSelectedFormat,
        Title);

    /// <summary>Gets the text read by screen readers for the button that removes the contact from the choice.</summary>
    public string RemoveDescription => string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.DashboardWidgetRemoveContactFormat, Title);

    /// <summary>Gets the command that adds the contact to the choice or removes it.</summary>
    [RelayCommand]
    private void Toggle() => _toggle(this);
}
