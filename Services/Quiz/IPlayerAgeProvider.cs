using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>Supplies the age stored with every game measurement (issue #85).</summary>
public interface IPlayerAgeProvider
{
    /// <summary>Gets the age of the primary user in years, or <c>null</c> when no plausible date of birth is known.</summary>
    Task<int?> GetPrimaryUserAgeAsync();
}

/// <summary>Reads the age for a record that must never be lost because the age cannot be read (issue #94).</summary>
public static class PlayerAgeProviderExtensions
{
    /// <summary>Gets the age of the primary user; no provider or a failure leaves it unknown instead of losing the record.</summary>
    /// <param name="ages">The provider, or <c>null</c> for none.</param>
    /// <param name="logger">The logger of the caller.</param>
    public static async Task<int?> TryGetPrimaryUserAgeAsync(this IPlayerAgeProvider? ages, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (ages is null)
        {
            return null;
        }

        try
        {
            return await ages.GetPrimaryUserAgeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Reading the player age failed; the record is stored without it.");
            return null;
        }
    }
}
