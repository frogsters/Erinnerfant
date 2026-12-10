using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for recalling yesterday's events.
/// </summary>
public partial class RecallViewModel : ViewModelBase
{
    private readonly IDatabaseService _database;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private string question = AppResources.RecallQuestion;

    [ObservableProperty]
    private string hint = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<Event> yesterdayEvents = Array.Empty<Event>();

    [ObservableProperty]
    private string userAnswer = string.Empty;

    [ObservableProperty]
    private bool showAnswer;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallViewModel"/> class.
    /// </summary>
    public RecallViewModel(
        IDatabaseService database,
        INavigationService navigation,
        ILogger<RecallViewModel> logger)
        : base(logger)
    {
        _database = database;
        _navigation = navigation;
    }

    /// <summary>Loads yesterday's events and resets the question state.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        ShowAnswer = false;
        YesterdayEvents = await _database.GetEventsForDateAsync(DateTime.Today.AddDays(-1));

        if (YesterdayEvents.Count == 0)
        {
            Question = AppResources.RecallNothingLogged;
            Hint = AppResources.RecallNothingLoggedHint;
        }
        else
        {
            Question = AppResources.RecallQuestion;
            Hint = AppResources.RecallHint;
        }
    });

    [RelayCommand]
    private void RevealAnswer() => ShowAnswer = true;

    [RelayCommand]
    private Task BackToMainAsync() => _navigation.GoToAsync(Routes.Main);
}
