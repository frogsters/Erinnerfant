using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>One line of the elephant's feed overview (issue #31): an activity and how well it fed the elephant.</summary>
/// <param name="Glyph">Icon of the activity.</param>
/// <param name="Title">Name of the activity, e.g. "Anrufe".</param>
/// <param name="ValueText">What was counted, e.g. "1 von 2 Telefonaten", or that the activity is off.</param>
/// <param name="IsFed">Whether the activity fully fed the elephant.</param>
/// <param name="IsAvailable">Whether the activity counts at all.</param>
/// <param name="Fill">Share of the target reached, from 0 to 1, e.g. for a progress bar.</param>
public sealed record DashboardTamagotchiFeedItem(string Glyph, string Title, string ValueText, bool IsFed, bool IsAvailable, double Fill)
{
    /// <summary>Gets the text read by screen readers.</summary>
    public string AccessibleText => string.Format(CultureInfo.CurrentCulture, AppResources.TamagotchiCategoryAccessibleFormat, Title, ValueText);
}
