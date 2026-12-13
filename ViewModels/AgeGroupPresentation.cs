using System.Globalization;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>The German wording of an <see cref="AgeGroup"/> (issue #94).</summary>
public static class AgeGroupPresentation
{
    /// <summary>Gets the title of a group, e.g. "Unter 60 Jahre", "70 bis 79 Jahre" or "90 Jahre und älter".</summary>
    public static string GetTitle(AgeGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return group switch
        {
            { MinAge: 0, MaxAge: { } max } => string.Format(CultureInfo.CurrentCulture, AppResources.AgeGroupUnderFormat, max + 1),
            { MaxAge: { } max } => string.Format(CultureInfo.CurrentCulture, AppResources.AgeGroupBetweenFormat, group.MinAge, max),
            _ => string.Format(CultureInfo.CurrentCulture, AppResources.AgeGroupOpenFormat, group.MinAge)
        };
    }
}
