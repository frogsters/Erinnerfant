using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The profile information page of the admin tier (issue #83): the collected profile answers of the
/// "Durchgerüttelt" (issues #32, #35), moved out of the key figure dashboard onto their own One UI style page.
/// </summary>
public partial class AdminProfileViewModel : AdminViewModelBase
{
    private readonly IProfileAnswerRepository _profileAnswers;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileAnswers), nameof(IsProfileEmpty), nameof(ProfileCountText))]
    private IReadOnlyList<AdminProfileAnswerItemViewModel> profileAnswers = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminProfileViewModel"/> class.
    /// </summary>
    public AdminProfileViewModel(
        IProfileAnswerRepository profileAnswers,
        IAdminSessionService adminSession,
        ILogger<AdminProfileViewModel> logger)
        : base(adminSession, logger)
    {
        _profileAnswers = profileAnswers;
    }

    /// <summary>Gets a value indicating whether at least one profile answer is shown.</summary>
    public bool HasProfileAnswers => ProfileAnswers.Count > 0;

    /// <summary>Gets a value indicating whether the empty profile state is shown.</summary>
    public bool IsProfileEmpty => ProfileAnswers.Count == 0;

    /// <summary>Gets how many questions have a real answer.</summary>
    public string ProfileCountText => ProfileAnswers.Count == 1
        ? AppResources.AdminDashboardProfileCountOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardProfileCountFormat, ProfileAnswers.Count);

    /// <summary>Reads the collected profile answers.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        var records = await _profileAnswers.GetAllAsync();
        ProfileAnswers = ProfileAnswerOverview.Build(records).Select(s => new AdminProfileAnswerItemViewModel(s)).ToList();
    });
}
