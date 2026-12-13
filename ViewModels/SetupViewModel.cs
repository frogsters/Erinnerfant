using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Initial setup view model for the primary user's name and year of birth (issue #85).
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string birthYear = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.SetupQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupViewModel"/> class.
    /// </summary>
    public SetupViewModel(
        IPersonRepository people,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<SetupViewModel> logger)
        : base(logger)
    {
        _timeProvider = timeProvider;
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
            BirthYear = person.BirthYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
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

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        if (!int.TryParse(BirthYear.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var year) || !PlayerAge.IsPlausibleBirthYear(year, today))
        {
            StatusMessage = AppResources.SetupBirthYearRequired;
            return;
        }

        var person = await _people.GetPrimaryPersonAsync() ?? new Person
        {
            Id = Guid.NewGuid(),
            IsPrimaryUser = true
        };
        person.Name = UserName.Trim();
        person.BirthYear = year;

        await _people.SavePersonAsync(person);
        await _navigation.GoToAsync(Routes.Main);
    });
}
