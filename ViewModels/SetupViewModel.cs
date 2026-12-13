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
/// Initial setup view model for the primary user's name and exact date of birth (issues #85, #94). The date is chosen with
/// the date picker; its starting point is only a suggestion, so it counts only once the user has picked it.
/// </summary>
public partial class SetupViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private bool _isLoading;
    private bool _isBirthDateChosen;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private DateTime birthDate;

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
        BirthDate = PlayerAge.SuggestedBirthDate(null, Today).ToDateTime(TimeOnly.MinValue);
        _isBirthDateChosen = false;
    }

    /// <summary>Gets the earliest date the picker offers.</summary>
    public DateTime MinimumBirthDate => PlayerAge.EarliestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets the latest date the picker offers.</summary>
    public DateTime MaximumBirthDate => PlayerAge.LatestBirthDate(Today).ToDateTime(TimeOnly.MinValue);

    /// <summary>Gets a value indicating whether the user has picked the date of birth, as opposed to the suggested start.</summary>
    public bool IsBirthDateChosen => _isBirthDateChosen;

    private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    partial void OnBirthDateChanged(DateTime value)
    {
        if (!_isLoading)
        {
            _isBirthDateChosen = true;
            OnPropertyChanged(nameof(IsBirthDateChosen));
        }
    }

    /// <summary>Prefills the name and the date when setup is opened again from the menu.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        if (person is null)
        {
            return;
        }

        _isLoading = true;
        try
        {
            UserName = person.Name;
            var known = PlayerAge.FromBirthDate(person.BirthDate, Today) is not null;
            BirthDate = known ? person.BirthDate!.Value.Date : PlayerAge.SuggestedBirthDate(person.BirthYear, Today).ToDateTime(TimeOnly.MinValue);
            _isBirthDateChosen = known;
            OnPropertyChanged(nameof(IsBirthDateChosen));
        }
        finally
        {
            _isLoading = false;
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

        if (!_isBirthDateChosen || !PlayerAge.IsPlausibleBirthDate(DateOnly.FromDateTime(BirthDate), Today))
        {
            StatusMessage = AppResources.SetupBirthDateRequired;
            return;
        }

        var person = await _people.GetPrimaryPersonAsync() ?? new Person
        {
            Id = Guid.NewGuid(),
            IsPrimaryUser = true
        };
        person.Name = UserName.Trim();
        person.BirthDate = BirthDate.Date;
        person.BirthYear = null;

        await _people.SavePersonAsync(person);
        await _navigation.GoToAsync(Routes.Main);
    });
}
