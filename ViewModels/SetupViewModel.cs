using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Initial setup view model for name and optional family members.
/// </summary>
public partial class SetupViewModel : ObservableObject
{
    private readonly IDatabaseService _database;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string statusMessage = "Wie heißt du?";

    public SetupViewModel(IDatabaseService database)
    {
        _database = database;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserName))
        {
            StatusMessage = "Bitte deinen Namen eingeben.";
            return;
        }

        var person = new Person
        {
            Id = Guid.NewGuid(),
            Name = UserName.Trim(),
            IsPrimaryUser = true
        };

        await _database.SavePersonAsync(person);
        await Shell.Current.GoToAsync("//MainPage");
    }
}
