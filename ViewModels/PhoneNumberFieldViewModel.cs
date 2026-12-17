using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>One phone number field of the contact editor of the phone page (issue #97).</summary>
public sealed partial class PhoneNumberFieldViewModel : ObservableObject
{
    [ObservableProperty]
    private string number;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneNumberFieldViewModel"/> class.
    /// </summary>
    /// <param name="dataId">Address book row of a stored number, or <c>null</c> for a new one.</param>
    /// <param name="number">The number.</param>
    /// <param name="remove">Removes the field.</param>
    public PhoneNumberFieldViewModel(long? dataId, string number, Action<PhoneNumberFieldViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(remove);
        DataId = dataId;
        this.number = number;
        RemoveCommand = new RelayCommand(() => remove(this));
    }

    /// <summary>Gets the address book row of a stored number, or <c>null</c> for a new one.</summary>
    public long? DataId { get; }

    /// <summary>Gets the command that removes the field.</summary>
    public IRelayCommand RemoveCommand { get; }
}
