using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Initial setup view model for the primary user's name.
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.SetupQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupViewModel"/> class.
    /// </summary>
    public SetupViewModel(
        IPersonRepository people,
        INavigationService navigation,
        ILogger<SetupViewModel> logger)
        : base(logger)
    {
        _people = people;
        _navigation = navigation;
    }

    /// <summary>Prefills the name when setup is opened again from the menu.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        if (person is not null)
        {
            UserName = person.Name;
        }
    });

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(UserName))
        {
            StatusMessage = AppResources.SetupNameRequired;
            return;
        }

        var person = await _people.GetPrimaryPersonAsync() ?? new Person
        {
            Id = Guid.NewGuid(),
            IsPrimaryUser = true
        };
        person.Name = UserName.Trim();

        await _people.SavePersonAsync(person);
        await _navigation.GoToAsync(Routes.Main);
    });
}
