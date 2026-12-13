using Erinnerfant.Data;

namespace Erinnerfant.Services.Quiz;

/// <summary>Reads the age of the primary user from the date of birth given in setup (issues #85, #94).</summary>
public sealed class PlayerAgeProvider : IPlayerAgeProvider
{
    private readonly IPersonRepository _people;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerAgeProvider"/> class.
    /// </summary>
    public PlayerAgeProvider(IPersonRepository people, TimeProvider timeProvider)
    {
        _people = people;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<int?> GetPrimaryUserAgeAsync()
    {
        var person = await _people.GetPrimaryPersonAsync().ConfigureAwait(false);
        return PlayerAge.FromBirthDate(person?.BirthDate, DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime));
    }
}
