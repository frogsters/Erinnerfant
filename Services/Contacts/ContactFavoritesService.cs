using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactFavoritesService"/>: the favorites are the start page contacts chosen in the dashboard widget
/// settings, so there is one list for the editor, the settings and the start page.
/// </summary>
public sealed class ContactFavoritesService : IContactFavoritesService
{
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly IContactService _contacts;
    private readonly ILogger<ContactFavoritesService> _logger;
    private readonly SemaphoreSlim _migrationGate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactFavoritesService"/> class.
    /// </summary>
    public ContactFavoritesService(IDashboardWidgetSettingsService widgets, IContactService contacts, ILogger<ContactFavoritesService> logger)
    {
        _widgets = widgets;
        _contacts = contacts;
        _logger = logger;
    }

    /// <inheritdoc />
    public IReadOnlySet<Guid> FavoriteIds => _widgets.Current.SelectedContactIds;

    /// <inheritdoc />
    public async Task EnsureMigratedAsync()
    {
        if (_widgets.Current.ContactFavoritesMigrated)
        {
            return;
        }

        await _migrationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            var current = _widgets.Current;
            if (current.ContactFavoritesMigrated)
            {
                return;
            }

            // Decision: a manual choice stays as it is; without one, exactly the contacts of the former automatic choice
            // become favorites, so the start page looks the same after the update instead of turning empty.
            var favorites = current.SelectedContactIds.Count > 0
                ? current.SelectedContactIds
                : StartPageContacts.SelectLegacyAutomatic(await _contacts.GetContactsAsync().ConfigureAwait(false))
                    .Select(c => c.Id)
                    .ToHashSet();
            _widgets.Save(_widgets.Current with { SelectedContactIds = favorites, ContactFavoritesMigrated = true });
            _logger.LogInformation("Start page contacts migrated to {Count} favorites", favorites.Count);
        }
        finally
        {
            _migrationGate.Release();
        }
    }

    /// <inheritdoc />
    public bool IsFavorite(Guid contactId) => FavoriteIds.Contains(contactId);

    /// <inheritdoc />
    public void SetFavorite(Guid contactId, bool isFavorite)
    {
        var current = _widgets.Current;
        if (current.SelectedContactIds.Contains(contactId) == isFavorite)
        {
            return;
        }

        var favorites = current.SelectedContactIds.ToHashSet();
        if (isFavorite)
        {
            favorites.Add(contactId);
        }
        else
        {
            favorites.Remove(contactId);
        }

        // Marking a favorite by hand also settles the migration: the choice is explicit from now on.
        _widgets.Save(current with { SelectedContactIds = favorites, ContactFavoritesMigrated = true });
        _logger.LogInformation("Contact {ContactId} favorite: {IsFavorite}", contactId, isFavorite);
    }
}
