using Erinnerfant.Data;
using Erinnerfant.Models;

namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="ISetupRequirementService"/> on the primary person.</summary>
public sealed class SetupRequirementService : ISetupRequirementService
{
    private readonly IPersonRepository _people;
    private readonly TimeProvider _timeProvider;
    private int _offered;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupRequirementService"/> class.
    /// </summary>
    public SetupRequirementService(IPersonRepository people, TimeProvider timeProvider)
    {
        _people = people;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets a value indicating whether the person lacks a value that setup asks for.</summary>
    /// <param name="person">The primary person, or <c>null</c> when none exists.</param>
    /// <param name="today">The local day, to judge the date of birth.</param>
    public static bool IsValueMissing(Person? person, DateOnly today) =>
        person is null
        || string.IsNullOrWhiteSpace(person.Name)
        || PlayerAge.FromBirthDate(person.BirthDate, today) is null;

    /// <inheritdoc />
    public async Task<bool> ShouldOfferSetupAsync(CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref _offered) != 0)
        {
            return false;
        }

        var person = await _people.GetPrimaryPersonAsync().ConfigureAwait(false);
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        return IsValueMissing(person, today) && Interlocked.Exchange(ref _offered, 1) == 0;
    }
}
