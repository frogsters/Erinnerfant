namespace Erinnerfant.Models;

/// <summary>
/// A person in the household (primary user or family member).
/// </summary>
public class Person
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Relationship { get; set; }

    public bool IsPrimaryUser { get; set; }
}
