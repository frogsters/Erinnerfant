namespace Erinnerfant.ViewModels;

/// <summary>One age group line of the admin games section (issue #85).</summary>
/// <param name="Title">The age group, e.g. "70–79".</param>
/// <param name="Detail">Rounds, actual mean and the expected band.</param>
/// <param name="Verdict">Whether the mean lies below, inside or above the band; empty without rounds.</param>
/// <param name="Rounds">The number of rounds, for the distribution.</param>
public sealed record AdminAgeGroupItem(string Title, string Detail, string Verdict, int Rounds);
