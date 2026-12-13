namespace Erinnerfant.Services.Quiz;

/// <summary>Supplies the age stored with every game measurement (issue #85).</summary>
public interface IPlayerAgeProvider
{
    /// <summary>Gets the age of the primary user in years, or <c>null</c> when no year of birth is known.</summary>
    Task<int?> GetPrimaryUserAgeAsync();
}
