using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="ISetupRequirementService"/> on the primary person and the re-onboarding marker.</summary>
public sealed class SetupRequirementService : ISetupRequirementService
{
    private readonly IPersonRepository _people;
    private readonly TimeProvider _timeProvider;
    private readonly ISetupReonboardingStore? _reonboarding;
    private int _offered;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupRequirementService"/> class.
    /// </summary>
    /// <param name="people">The person repository.</param>
    /// <param name="timeProvider">Clock used to judge the date of birth.</param>
    /// <param name="reonboarding">Marker of the one-time re-run after an update; <c>null</c> disables the re-run.</param>
    public SetupRequirementService(IPersonRepository people, TimeProvider timeProvider, ISetupReonboardingStore? reonboarding = null)
    {
        _people = people;
        _timeProvider = timeProvider;
        _reonboarding = reonboarding;
    }

    /// <summary>Gets a value indicating whether the person lacks a value that setup asks for.</summary>
    /// <param name="person">The primary person, or <c>null</c> when none exists.</param>
    /// <param name="today">The local day, to judge the date of birth.</param>
    public static bool IsValueMissing(Person? person, DateOnly today) =>
        person is null
        || string.IsNullOrWhiteSpace(person.Name)
        || PlayerAge.FromBirthDate(person.BirthDate, today) is null;

    /// <summary>
    /// Pure decision: first setup when a required value is missing; otherwise the one-time re-run when the marker is older
    /// than <see cref="ISetupReonboardingStore.CurrentVersion"/>; otherwise nothing.
    /// </summary>
    /// <param name="setupIncomplete">Whether the primary person lacks a name or a plausible date of birth.</param>
    /// <param name="completedReonboardingVersion">The stored re-onboarding version.</param>
    public static SetupOffer Decide(bool setupIncomplete, int completedReonboardingVersion)
    {
        if (setupIncomplete)
        {
            return SetupOffer.FirstSetup;
        }

        return completedReonboardingVersion < ISetupReonboardingStore.CurrentVersion
            ? SetupOffer.Reonboarding
            : SetupOffer.None;
    }

    /// <inheritdoc />
    public async Task<SetupOffer> GetOfferAsync(CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref _offered) != 0)
        {
            return SetupOffer.None;
        }

        var person = await _people.GetPrimaryPersonAsync().ConfigureAwait(false);
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var offer = _reonboarding is null
            ? (IsValueMissing(person, today) ? SetupOffer.FirstSetup : SetupOffer.None)
            : Decide(IsValueMissing(person, today), _reonboarding.CompletedVersion);
        return offer != SetupOffer.None && Interlocked.Exchange(ref _offered, 1) == 0 ? offer : SetupOffer.None;
    }

    /// <inheritdoc />
    public async Task<bool> ShouldOfferSetupAsync(CancellationToken cancellationToken = default) =>
        await GetOfferAsync(cancellationToken).ConfigureAwait(false) != SetupOffer.None;
}
