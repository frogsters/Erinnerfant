using Erinnerfant.Data;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactReminderService"/> applying the <see cref="ContactReminderPolicy"/>.
/// </summary>
/// <remarks>
/// Before selecting, the last calls are refreshed from the call log at most every <see cref="RefreshInterval"/>,
/// so calls made while the background check was off are taken into account too.
/// </remarks>
public sealed class ContactReminderService : IContactReminderService
{
    /// <summary>Minimum time between two refreshes of the last calls.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(1);

    private readonly IContactRepository _contacts;
    private readonly IContactCallTracker _contactCalls;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactReminderService> _logger;
    private DateTime? _lastRefreshUtc;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactReminderService"/> class.
    /// </summary>
    public ContactReminderService(
        IContactRepository contacts,
        IContactCallTracker contactCalls,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        ILogger<ContactReminderService> logger)
    {
        _contacts = contacts;
        _contactCalls = contactCalls;
        _features = features;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactReminder>> GetDueRemindersAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        try
        {
            await _features.InitializeAsync(cancellationToken);
            if (!_features.IsEnabled(FeatureNames.Contacts))
            {
                return [];
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (_lastRefreshUtc is null || now - _lastRefreshUtc >= RefreshInterval)
            {
                _lastRefreshUtc = now;
                await _contactCalls.RefreshAsync(cancellationToken);
            }

            return ContactReminderPolicy.SelectDue(await _contacts.GetContactsAsync(), now)
                .Take(maxCount)
                .Select(c => new ContactReminder(c.Id, c.DisplayName, ContactReminderPolicy.GetText(c, now), c.PhotoUri, ContactReminderPolicy.GetOverdueRatio(c, now) ?? 1))
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Loading the contact reminders failed");
            return [];
        }
    }
}
