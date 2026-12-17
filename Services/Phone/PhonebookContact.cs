namespace Erinnerfant.Services.Phone;

/// <summary>A phone number of an address book contact with the id of its data row.</summary>
/// <param name="DataId">Id of the number's row in the address book, used to change or remove exactly this number.</param>
/// <param name="Number">The number as stored.</param>
public sealed record PhonebookNumber(long DataId, string Number);

/// <summary>The parts of an address book contact the phonebook edits (issue #97): the name and the phone numbers.</summary>
/// <param name="Id">Lookup key of the contact.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="Numbers">Phone numbers in the order of the address book.</param>
public sealed record PhonebookContactDetails(string Id, string DisplayName, IReadOnlyList<PhonebookNumber> Numbers);

/// <summary>A number in the contact editor.</summary>
/// <param name="DataId">The row of an existing number, or <c>null</c> for a new one.</param>
/// <param name="Number">The number as entered.</param>
public sealed record PhonebookNumberDraft(long? DataId, string Number);

/// <summary>A contact as entered in the contact editor of the phonebook.</summary>
/// <param name="DisplayName">The name as entered.</param>
/// <param name="Numbers">The numbers as entered; empty fields are ignored.</param>
public sealed record PhonebookContactDraft(string DisplayName, IReadOnlyList<PhonebookNumberDraft> Numbers);
