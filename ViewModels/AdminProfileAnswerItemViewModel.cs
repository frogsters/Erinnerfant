using System.Globalization;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>One collected profile answer of the "Durchgerüttelt" as shown on the admin dashboard (issues #32, #35).</summary>
public sealed class AdminProfileAnswerItemViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AdminProfileAnswerItemViewModel"/> class.
    /// </summary>
    public AdminProfileAnswerItemViewModel(ProfileAnswerSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        var culture = CultureInfo.CurrentCulture;
        Category = GetCategoryTitle(summary.Question.Category);
        Question = summary.Question.QuestionText;
        ProfileField = summary.Question.ProfileField;
        Answer = string.Format(culture, AppResources.AdminDashboardProfileAnswerFormat, summary.Answer);
        AnsweredAt = string.Format(
            culture,
            AppResources.AdminDashboardProfileAnsweredFormat,
            summary.AnsweredAtUtc.ToLocalTime().ToString("g", culture));
    }

    /// <summary>Gets the German category, e.g. "Familie".</summary>
    public string Category { get; }

    /// <summary>Gets the German question.</summary>
    public string Question { get; }

    /// <summary>Gets the profile field the answer builds, e.g. <c>birthPlace</c>.</summary>
    public string ProfileField { get; }

    /// <summary>Gets the recorded answer with its label.</summary>
    public string Answer { get; }

    /// <summary>Gets the local time of the answer with its label.</summary>
    public string AnsweredAt { get; }

    /// <summary>Gets the German name of a profile question category.</summary>
    public static string GetCategoryTitle(ProfileQuestionCategory category) => category switch
    {
        ProfileQuestionCategory.BasicData => AppResources.AdminDashboardProfileCategoryBasicData,
        ProfileQuestionCategory.Living => AppResources.AdminDashboardProfileCategoryLiving,
        ProfileQuestionCategory.Family => AppResources.AdminDashboardProfileCategoryFamily,
        ProfileQuestionCategory.DailyLife => AppResources.AdminDashboardProfileCategoryDailyLife,
        ProfileQuestionCategory.Health => AppResources.AdminDashboardProfileCategoryHealth,
        ProfileQuestionCategory.Biography => AppResources.AdminDashboardProfileCategoryBiography,
        ProfileQuestionCategory.Preferences => AppResources.AdminDashboardProfileCategoryPreferences,
        _ => AppResources.AdminDashboardProfileCategoryHabits
    };
}
