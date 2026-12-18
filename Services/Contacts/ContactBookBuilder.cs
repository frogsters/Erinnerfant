using Erinnerfant.Models;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Puts the contacts page together (issue #119): the Erinnerfant contacts by group, and optionally the other address book
/// entries, each contact only once.
/// </summary>
public static class ContactBookBuilder
{
    /// <summary>Builds the contents of the contacts page.</summary>
    /// <param name="stored">The stored contacts; only active ones with a group are Erinnerfant contacts.</param>
    /// <param name="storedNumbers">The phone numbers of the stored contacts.</param>
    /// <param name="addressBook">The entries of the device address book with phone numbers.</param>
    /// <param name="includeOthers">Whether the other address book entries are listed.</param>
    public static ContactBookContents Build(
        IReadOnlyList<SocialContact> stored,
        IReadOnlyList<ContactPhoneNumber> storedNumbers,
        IReadOnlyList<PhonebookEntry> addressBook,
        bool includeOthers)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(storedNumbers);
        ArgumentNullException.ThrowIfNull(addressBook);

        var numbersByContact = storedNumbers.ToLookup(n => n.ContactId);
        var photoByDeviceId = BuildPhotoLookup(addressBook);
        var appContacts = stored
            .Where(c => c.IsActive && c.Group is not null)
            .Select(c => new ContactBookEntry(
                c.DeviceContactId,
                c.Id,
                c.DisplayName,
                DistinctNumbers(numbersByContact[c.Id].Select(n => n.Number)),
                c.Group,
                ResolvePhotoUri(c.PhotoUri, c.DeviceContactId, photoByDeviceId)))
            .ToList();
        var groups = appContacts
            .GroupBy(e => e.Group!.Value)
            .OrderBy(g => g.Key)
            .Select(g => new ContactBookGroup(g.Key, g.OrderBy(SortName, StringComparer.CurrentCultureIgnoreCase).ToList()))
            .ToList();

        return new ContactBookContents(groups, includeOthers ? BuildOthers(appContacts, addressBook) : []);
    }

    /// <summary>
    /// Lists the address book entries that are no Erinnerfant contact, neither by their id nor by a number, each only once:
    /// an entry repeating the name and numbers of an earlier one is dropped, and so is an entry without a name whose numbers
    /// already belong to a listed one.
    /// </summary>
    private static List<ContactBookEntry> BuildOthers(IReadOnlyList<ContactBookEntry> appContacts, IReadOnlyList<PhonebookEntry> addressBook)
    {
        var appIds = appContacts.Select(e => e.DeviceContactId).ToHashSet(StringComparer.Ordinal);
        var appNumbers = new PhoneNumberIndex();
        appNumbers.AddRange(appContacts.SelectMany(e => e.PhoneNumbers));
        var candidates = addressBook
            .Where(e => !appIds.Contains(e.Id) && !e.PhoneNumbers.Any(appNumbers.Contains))
            .Select(e => new ContactBookEntry(e.Id, null, e.DisplayName, DistinctNumbers(e.PhoneNumbers), null, e.PhotoUri))
            .Where(e => e.PhoneNumbers.Count > 0)
            .ToList();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var named = new List<ContactBookEntry>();
        foreach (var entry in candidates.Where(e => e.HasName))
        {
            if (seen.Add(entry.DisplayName.ToUpperInvariant() + "|" + NumbersKey(entry)))
            {
                named.Add(entry);
            }
        }

        var namedNumbers = new PhoneNumberIndex();
        namedNumbers.AddRange(named.SelectMany(e => e.PhoneNumbers));
        var nameless = new List<ContactBookEntry>();
        foreach (var entry in candidates.Where(e => !e.HasName))
        {
            var coveredByName = entry.PhoneNumbers.All(namedNumbers.Contains);
            if (!coveredByName && seen.Add("#" + NumbersKey(entry)))
            {
                nameless.Add(entry);
            }
        }

        return named.Concat(nameless).OrderBy(SortName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static Dictionary<string, string> BuildPhotoLookup(IReadOnlyList<PhonebookEntry> addressBook)
    {
        var photos = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in addressBook)
        {
            if (!string.IsNullOrWhiteSpace(entry.PhotoUri) && !photos.ContainsKey(entry.Id))
            {
                photos[entry.Id] = entry.PhotoUri;
            }
        }

        return photos;
    }

    private static string? ResolvePhotoUri(string? storedPhotoUri, string deviceContactId, Dictionary<string, string> photoByDeviceId)
    {
        if (!string.IsNullOrWhiteSpace(storedPhotoUri))
        {
            return storedPhotoUri;
        }

        return photoByDeviceId.GetValueOrDefault(deviceContactId);
    }

    private static string SortName(ContactBookEntry entry) => entry.HasName ? entry.DisplayName : entry.PhoneNumbers.FirstOrDefault() ?? string.Empty;

    private static string NumbersKey(ContactBookEntry entry) =>
        string.Join(',', entry.PhoneNumbers.Select(n => PhoneNumberMatcher.GetMatchKey(n) ?? n).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));

    /// <summary>Keeps each number once, also when it is written differently.</summary>
    private static List<string> DistinctNumbers(IEnumerable<string> numbers)
    {
        var result = new List<string>();
        var seen = new PhoneNumberIndex(includeExactText: true);
        foreach (var number in numbers.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()))
        {
            if (!seen.Contains(number))
            {
                seen.Add(number);
                result.Add(number);
            }
        }

        return result;
    }
}
