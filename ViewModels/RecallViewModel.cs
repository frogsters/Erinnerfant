using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for recalling yesterday's events.
/// </summary>
public partial class RecallViewModel : ObservableObject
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

    public RecallViewModel(IDatabaseService database, INavigationService navigation)
    {
        _navigation = navigation;
        _database = database;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        YesterdayEvents = await _database.GetEventsForDateAsync(DateTime.Today.AddDays(-1));
        if (YesterdayEvents.Count == 0)
        {
            Question = AppResources.RecallNothingLogged;
            Hint = AppResources.RecallNothingLoggedHint;
        }
        else
        {
            Hint = AppResources.RecallHint;
        }
    }

    [RelayCommand]
    private void RevealAnswer()
    {
        ShowAnswer = true;
    }

    [RelayCommand]
    private async Task BackToMainAsync()
    {
        await _navigation.GoToAsync(Routes.Main);
    }
}
