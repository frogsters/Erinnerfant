namespace Erinnerfant.ViewModels;

/// <summary>One age group of the comparison section of the admin games page (issue #94).</summary>
/// <param name="Title">The age group, e.g. "70 bis 79 Jahre".</param>
/// <param name="Lines">One line per value (score, accuracy, time): mean, provisional expected range and verdict.</param>
public sealed record AdminDashboardAgeGroupItem(string Title, IReadOnlyList<string> Lines);
