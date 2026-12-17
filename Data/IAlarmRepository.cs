using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Persistence of the alarms of the clock page (issue #106).
/// </summary>
public interface IAlarmRepository
{
    /// <summary>Gets all alarms in no particular order.</summary>
    Task<List<Alarm>> GetAllAsync();

    /// <summary>Gets one alarm, or <c>null</c> if it does not exist.</summary>
    Task<Alarm?> GetAsync(Guid id);

    /// <summary>Inserts or replaces the given alarms in one transaction.</summary>
    Task SaveAsync(IEnumerable<Alarm> alarms);

    /// <summary>Deletes one alarm; an unknown id is ignored.</summary>
    Task DeleteAsync(Guid id);
}
